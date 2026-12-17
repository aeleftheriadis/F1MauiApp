import { calendarRounds, cooldownUntil, isClassification, maxAgeSeconds, maxBodyBytes, standingsRound } from './policy.js';

const encoder = new TextEncoder();
const stateKey = 'writer-claim';
const claimTtl = 5 * 60_000;
// Six provider bodies, each escaped again by the settlement envelope.
const batchBytes = 12 * maxBodyBytes + 1024;
const reply = status => new Response(null, { status, headers: { 'Cache-Control': 'no-store' } });
const shape = (value, ...keys) => value !== null && typeof value === 'object' && !Array.isArray(value)
  && Object.keys(value).length === keys.length && keys.every(key => Object.hasOwn(value, key));

export async function writerFetch(request, env) {
  const path = new URL(request.url);
  if (request.method !== 'POST' || path.search || !['/claim', '/settle'].includes(path.pathname)) return reply(404);
  const digest = env.JOLPICA_WRITER_KEY_DIGEST;
  if (typeof digest !== 'string' || !/^[0-9a-f]{64}$/.test(digest)) return reply(503);
  const key = /^Bearer ([A-Za-z0-9_-]{43})$/.exec(request.headers.get('Authorization') ?? '')?.[1];
  if (!key) return reply(401);
  const hash = new Uint8Array(await crypto.subtle.digest('SHA-256', encoder.encode(key)));
  let different = 0;
  for (let i = 0; i < hash.length; i++) different |= hash[i] ^ Number.parseInt(digest.slice(2 * i, 2 * i + 2), 16);
  if (different) return reply(401);
  try {
    return await env.JOLPICA_WRITER_GATE.getByName('jolpica-external-writer').fetch(request);
  } catch {
    console.error('Jolpica writer operation failed; claim may require operator review');
    return reply(503);
  }
}

async function settlement(request) {
  if (!request.body) return reply(400);
  const reader = request.body.getReader();
  const decoder = new TextDecoder('utf-8', { fatal: true });
  let bytes = 0;
  let text = '';
  try {
    for (;;) {
      const { value, done } = await reader.read();
      if (done) return JSON.parse(text + decoder.decode());
      bytes += value.byteLength;
      if (bytes > batchBytes) return reply(413);
      text += decoder.decode(value, { stream: true });
    }
  } catch {
    return reply(400);
  } finally {
    await reader.cancel().catch(() => {});
  }
}

function bodiesOf(value, count) {
  if (!Array.isArray(value) || value.length !== count) throw new Error('Invalid body count');
  return value.map(body => {
    if (typeof body !== 'string' || body.length > maxBodyBytes || encoder.encode(body).length > maxBodyBytes) {
      throw new Error('Invalid body size');
    }
    return JSON.parse(body)?.MRData;
  });
}

function recordsFor(batch, asOf) {
  const season = String(asOf.getUTCFullYear());
  if (!shape(batch, 'calendar', 'standings', 'classifications')) return null;
  const { calendar, standings, classifications } = batch;
  const rounds = calendarRounds(bodiesOf(calendar, 1)[0], season, asOf);
  const [drivers, constructors] = bodiesOf(standings, 2);
  const driverRound = standingsRound(drivers, season, 'DriverStandings');
  if (!rounds || !driverRound || driverRound !== standingsRound(constructors, season, 'ConstructorStandings')
      || !classifications || typeof classifications !== 'object' || Array.isArray(classifications)) return null;
  const records = [[`${season}/standings`, { bodies: standings }]];
  for (const [round, bodies] of Object.entries(classifications)) {
    if (!rounds.some(value => String(value) === round) || !isClassification(bodiesOf(bodies, 1)[0], season, round)) return null;
    records.push([`${season}/${round}/classification`, { bodies }]);
  }
  // The alpha build preflight uses calendar freshness; advance it only after the other writes succeed.
  records.push([`${season}/calendar`, { bodies: calendar, rounds }]);
  return records;
}

export async function handleWriterRequest(request, ctx, kv, clock = () => new Date()) {
  const path = new URL(request.url).pathname;
  if (path === '/claim') {
    return ctx.blockConcurrencyWhile(async () => {
      const state = await ctx.storage.get(stateKey);
      const now = clock();
      if (state !== undefined && (!Number.isFinite(state) || state > +now)) return reply(409);
      const claim = crypto.randomUUID();
      await ctx.storage.put(stateKey, { claim, started: +now });
      return Response.json({ claim, asOf: now.toISOString() }, { headers: { 'Cache-Control': 'no-store' } });
    });
  }
  if (path !== '/settle') return reply(404);
  const value = await settlement(request);
  if (value instanceof Response) return value;
  const throttle = shape(value, 'claim', 'retryAfter');
  if (!throttle && !shape(value, 'claim', 'snapshots')) return reply(400);
  if (throttle && value.retryAfter !== null && (typeof value.retryAfter !== 'string' || value.retryAfter.length > 128)) return reply(400);
  if (typeof value.claim !== 'string') return reply(400);

  const accepted = await ctx.blockConcurrencyWhile(async () => {
    const state = await ctx.storage.get(stateKey);
    const now = clock();
    if (state?.claim !== value.claim || state.writing || +now < state.started || +now - state.started > claimTtl) return reply(409);
    if (throttle || value.snapshots === null) {
      await ctx.storage.put(stateKey, throttle ? cooldownUntil(value.retryAfter, now) : 0);
      return reply(204);
    }
    const asOf = new Date(state.started);
    if (asOf.getUTCFullYear() !== now.getUTCFullYear()) return reply(409);
    let records;
    try { records = recordsFor(value.snapshots, asOf); } catch { return reply(400); }
    if (!records) return reply(400);
    await ctx.storage.put(stateKey, { ...state, writing: true });
    return { records, fetchedAt: asOf.toISOString() };
  });
  if (accepted instanceof Response) return accepted;
  // KV is not transactional; if a write fails, preserve the persistent lock for reconciliation.
  for (const [key, record] of accepted.records) {
    await kv.put(key, JSON.stringify({ fetchedAt: accepted.fetchedAt, ...record }), { expirationTtl: maxAgeSeconds });
  }
  await ctx.storage.put(stateKey, 0);
  return reply(204);
}
