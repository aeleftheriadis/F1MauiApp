import {
  calendarRounds, cooldownUntil, isClassification, license, maxAgeSeconds, maxBodyBytes, origin, routeKey,
  standingsRound, userAgent,
} from './policy.js';

const miss = () => new Response('cache miss', { status: 404, headers: { 'Cache-Control': 'no-store' } });
const authUnavailable = () => new Response(null, { status: 503, headers: { 'Cache-Control': 'no-store' } });
const unauthorized = () => new Response(null, { status: 401, headers: {
  'Cache-Control': 'no-store', 'WWW-Authenticate': 'Bearer',
} });
const encoder = new TextEncoder();

async function getSnapshot(kv, key, now) {
  const value = await kv.get(key, 'json');
  const age = +now - Date.parse(value?.fetchedAt);
  return age >= 0 && age < maxAgeSeconds * 1000 && Array.isArray(value.bodies) ? value : null;
}

export async function readSnapshot(request, kv, now) {
  if (request.method !== 'GET') return new Response(null, { status: 405, headers: { Allow: 'GET' } });
  const season = String(now.getUTCFullYear());
  const key = routeKey(new URL(request.url), season);
  if (!key) return miss();
  try {
    if (key.endsWith('/classification')) {
      const calendar = await getSnapshot(kv, `${season}/calendar`, now);
      if (!calendar?.rounds?.includes(Number(key.split('/')[1]))) return miss();
    }
    const value = await getSnapshot(kv, key, now);
    if (!value) return miss();
    return Response.json({ fetchedAt: value.fetchedAt, bodies: value.bodies }, { headers: {
      'Cache-Control': 'no-store',
      Link: `<${origin}>; rel="cite-as", <${license}>; rel="license"`,
    } });
  } catch {
    return new Response('cache unavailable', { status: 503, headers: { 'Cache-Control': 'no-store' } });
  }
}

async function readBody(response) {
  if (!response.body) return null;
  const reader = response.body.getReader();
  const decoder = new TextDecoder('utf-8', { fatal: true });
  let length = 0;
  let body = '';
  try {
    for (;;) {
      const { value, done } = await reader.read();
      if (done) return body + decoder.decode();
      length += value.byteLength;
      if (length > maxBodyBytes) return null;
      body += decoder.decode(value, { stream: true });
    }
  } finally {
    await reader.cancel();
  }
}

export async function refreshSnapshots(kv, fetchUpstream, now, wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms)), clock = () => now) {
  const season = String(now.getUTCFullYear());
  let called = false;
  let notBefore = 0;

  async function read(path) {
    if (notBefore) return null;
    if (called) await wait(1000);
    called = true;
    let response;
    try {
      response = await fetchUpstream(`${origin}${path}`, {
        headers: { 'User-Agent': userAgent, Accept: 'application/json' },
        // Older Workers compatibility dates reject `error` before sending the request.
        redirect: 'manual', signal: AbortSignal.timeout(5000),
      });
    } catch (error) {
      console.warn('Jolpica refresh request failed', path, error.name);
      return null;
    }
    if (response.status === 429) {
      notBefore = cooldownUntil(response.headers.get('Retry-After'), clock());
      console.warn('Jolpica refresh throttled until', new Date(notBefore).toISOString());
      // A broken 429 body must not prevent settlement of the known deadline.
      await response.body?.cancel().catch(() => {});
      return null;
    }
    if (!response.ok) {
      console.warn('Jolpica refresh upstream HTTP status', path, response.status);
      await response.body?.cancel();
      if (response.status === 403) {
        // A challenge or denial is not transient per-request; stop this batch and back off before the next run.
        notBefore = cooldownUntil(response.headers.get('Retry-After'), clock());
      }
      return null;
    }
    try {
      const body = await readBody(response);
      if (body !== null) return { body, data: JSON.parse(body)?.MRData };
    } catch {
      // Do not log the provider's body or the JSON parser error, which may quote it.
    }
    console.warn('Jolpica refresh upstream body unreadable', path);
    return null;
  }

  const put = (key, snapshot) => kv.put(`${season}/${key}`, JSON.stringify({ fetchedAt: clock().toISOString(), ...snapshot }), {
    expirationTtl: maxAgeSeconds,
  });
  const previous = await getSnapshot(kv, `${season}/calendar`, now);
  const calendar = await read(`${season}.json?limit=30`);
  const rounds = calendarRounds(calendar?.data, season, now);
  if (rounds) await put('calendar', { bodies: [calendar.body], rounds });
  else if (calendar) console.warn('Jolpica refresh calendar payload invalid');

  const drivers = await read(`${season}/driverStandings.json?limit=100`);
  const constructors = await read(`${season}/constructorStandings.json?limit=100`);
  const driverRound = standingsRound(drivers?.data, season, 'DriverStandings');
  if (driverRound && driverRound === standingsRound(constructors?.data, season, 'ConstructorStandings')) {
    await put('standings', { bodies: [drivers.body, constructors.body] });
  }

  for (const round of rounds ?? previous?.rounds ?? []) {
    const item = await read(`${season}/${round}/results.json`);
    if (isClassification(item?.data, season, round)) {
      await put(`${round}/classification`, { bodies: [item.body] });
    }
  }
  return notBefore;
}

export default {
  async fetch(request, env) {
    let digests;
    try {
      digests = JSON.parse(env.JOLPICA_ALPHA_KEY_DIGESTS);
    } catch {
      return authUnavailable();
    }
    if (!Array.isArray(digests) || digests.length === 0 || !digests.every(
      digest => typeof digest === 'string' && digest.length === 64 && /^[0-9a-f]{64}$/.test(digest))) {
      return authUnavailable();
    }
    const key = /^Bearer ([A-Za-z0-9_-]{43})$/i.exec(request.headers.get('Authorization') ?? '')?.[1];
    if (!key) return unauthorized();
    const digest = await crypto.subtle.digest('SHA-256', encoder.encode(key));
    let hex = '';
    for (const byte of new Uint8Array(digest)) hex += byte.toString(16).padStart(2, '0');
    if (!digests.includes(hex)) return unauthorized();
    return readSnapshot(request, env.JOLPICA_CACHE, new Date());
  },
  scheduled(_controller, env, ctx) {
    if (!env.JOLPICA_REFRESH) throw new Error('Missing JOLPICA_REFRESH binding');
    ctx.waitUntil(env.JOLPICA_REFRESH.getByName('jolpica-refresh').run());
  },
};
