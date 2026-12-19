import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { test } from 'node:test';
import readWorker from '../src/index.js';
import { maxAgeSeconds, maxBodyBytes, origin } from '../src/policy.js';
import { writerFetch, handleWriterRequest } from '../src/external-writer.js';
import { collectSnapshots } from '../src/external-collector.js';

const season = '2026';
const start = Date.parse(`${season}-03-08T00:00:00Z`);
const writerKey = Buffer.alloc(32, 1).toString('base64url');
const readKey = Buffer.alloc(32, 2).toString('base64url');
const digest = key => createHash('sha256').update(key).digest('hex');
const source = 'https://writer.test';
const body = table => JSON.stringify({ MRData: { total: '1', ...table } });
const race = { season, round: '1', date: `${season}-03-01`, raceName: 'Race', Circuit: { circuitId: 'track' } };
const row = { position: '1', wins: '1', points: '25', Driver: { driverId: 'driver' }, Constructor: { constructorId: 'team' } };
const races = entry => body({ RaceTable: { season, Races: [entry] } });
const standings = (kind, round = '1') => body({ StandingsTable: { StandingsLists: [{ season, round, [kind]: [row] }] } });
const snapshots = {
  calendar: [races(race)],
  standings: [standings('DriverStandings'), standings('ConstructorStandings')],
  classifications: { '1': [races({ ...race, Results: [row] })] },
};

function fixture() {
  let time = start;
  let sequence = Promise.resolve();
  const state = new Map();
  const values = new Map();
  const kv = {
    async get(key) { return values.get(key) ?? null; },
    async put(key, value, options) {
      assert.deepEqual(options, { expirationTtl: maxAgeSeconds });
      values.set(key, JSON.parse(value));
    },
  };
  const ctx = {
    storage: {
      async get(key) { return state.get(key); },
      async put(key, value) { state.set(key, value); },
    },
    blockConcurrencyWhile(callback) {
      const task = sequence.then(callback);
      sequence = task.catch(() => {});
      return task;
    },
  };
  const env = {
    JOLPICA_WRITER_KEY_DIGEST: digest(writerKey),
    JOLPICA_WRITER_GATE: { getByName: () => ({ fetch: request => handleWriterRequest(request, ctx, kv, () => new Date(time)) }) },
  };
  const writer = (url, options) => writerFetch(new Request(url, options), env);
  const post = (path, payload) => writer(`${source}/${path}`, {
    method: 'POST', headers: { Authorization: `Bearer ${writerKey}` }, body: JSON.stringify(payload),
  });
  const claim = async () => {
    const response = await post('claim');
    assert.equal(response.status, 200);
    return (await response.json()).claim;
  };
  return { env, writer, post, claim, kv, values, shift: ms => { time += ms; } };
}

function upstream(replies = []) {
  const urls = [`${season}.json?limit=30`, `${season}/driverStandings.json?limit=100`,
    `${season}/constructorStandings.json?limit=100`, `${season}/1/results.json`];
  const bodies = [...snapshots.calendar, ...snapshots.standings, ...snapshots.classifications['1']];
  const calls = [];
  return { calls, async fetch(url, options) {
    assert.equal(url, `${origin}${urls[calls.length]}`);
    assert.equal(options.redirect, 'manual');
    assert.equal(new Headers(options.headers).has('Authorization'), false);
    const response = replies[calls.length] ?? new Response(bodies[calls.length]);
    calls.push(url);
    return response;
  } };
}

function runCollector(target, upstream, wait = async () => {}) {
  return collectSnapshots(source, writerKey, { fetchWriter: target.writer, fetchUpstream: upstream.fetch, wait });
}

test('unauthorized writer requests never reach the gate', async () => {
  const target = fixture();
  target.env.JOLPICA_WRITER_GATE.getByName = () => assert.fail('gate must not be accessed');
  for (const key of ['', readKey]) {
    const response = await target.writer(`${source}/settle`, { method: 'POST', headers: { Authorization: `Bearer ${key}` }, body: 'not JSON' });
    assert.equal(response.status, 401);
  }
  delete target.env.JOLPICA_WRITER_KEY_DIGEST;
  assert.equal((await target.post('claim')).status, 503);
});

test('paced collector writes snapshots readable by the unchanged enrolled reader', async t => {
  t.mock.timers.enable({ apis: ['Date'], now: start });
  const target = fixture();
  const provider = upstream();
  const waits = [];
  assert.equal(await runCollector(target, provider, async ms => { waits.push(ms); }), 'published');
  assert.equal(provider.calls.length, 4);
  assert.deepEqual(waits, [1000, 1000, 1000]);
  const env = { JOLPICA_CACHE: target.kv, JOLPICA_ALPHA_KEY_DIGESTS: JSON.stringify([digest(readKey)]) };
  for (const [route, bodies] of Object.entries({ calendar: snapshots.calendar, standings: snapshots.standings, '1/classification': snapshots.classifications['1'] })) {
    const url = `https://read.test/v1/${season}/${route}`;
    assert.equal((await readWorker.fetch(new Request(url), env)).status, 401);
    const response = await readWorker.fetch(new Request(url, { headers: { Authorization: `Bearer ${readKey}` } }), env);
    assert.equal(response.status, 200);
    assert.deepEqual(await response.json(), { fetchedAt: new Date(start).toISOString(), bodies });
  }
});

test('bad or oversized settlements cannot write, release or settle another claim', async () => {
  const target = fixture();
  const claim = await target.claim();
  for (const invalid of [
    { ...snapshots, standings: [snapshots.standings[0], standings('ConstructorStandings', '2')] },
    { ...snapshots, calendar: [' '.repeat(maxBodyBytes + 1)] },
    { ...snapshots, fetchedAt: new Date(start).toISOString() },
    { ...snapshots, classifications: { '2': snapshots.classifications['1'] } },
  ]) assert.equal((await target.post('settle', { claim, snapshots: invalid })).status, 400);
  assert.equal((await target.post('settle', { claim: crypto.randomUUID(), snapshots })).status, 409);
  assert.equal((await target.post('claim')).status, 409);
  assert.equal(target.values.size, 0);
  assert.equal((await target.post('settle', { claim, snapshots })).status, 204);
  assert.equal((await target.post('settle', { claim, snapshots })).status, 409);
});

test('429 discards partial snapshots and blocks another runner until the stored deadline', async () => {
  const target = fixture();
  const provider = upstream([undefined, new Response(null, { status: 429, headers: { 'Retry-After': '7200' } })]);
  assert.equal(await runCollector(target, provider), 'throttled');
  assert.equal(provider.calls.length, 2);
  assert.equal(target.values.size, 0);
  target.shift(7_200_000 - 1);
  const blocked = upstream();
  assert.equal(await runCollector(target, blocked), 'blocked');
  assert.equal(blocked.calls.length, 0);
  target.shift(1);
  await target.claim();
});

test('a rejected or interrupted writer never silently reopens admission', async () => {
  const target = fixture();
  const claims = await Promise.all([target.post('claim'), target.post('claim')]);
  assert.deepEqual(claims.map(response => response.status).sort(), [200, 409]);
  const { claim } = await claims[0].json();
  const put = target.kv.put;
  target.kv.put = async (key, ...args) => {
    if (key.endsWith('/classification')) throw new Error('injected storage failure');
    return put(key, ...args);
  };
  assert.equal((await target.post('settle', { claim, snapshots })).status, 503);
  assert.equal(target.values.has(`${season}/calendar`), false, 'failed batch must not advance calendar freshness');
  assert.equal((await target.post('settle', { claim, snapshots })).status, 409);
  target.shift(24 * 3600_000);
  assert.equal((await target.post('claim')).status, 409);
});

test('expired claims and requests above the aggregate byte cap fail closed', async () => {
  const target = fixture();
  const claim = await target.claim();
  const huge = ' '.repeat(4 * 1024 * 1024);
  assert.equal((await target.writer(`${source}/settle`, {
    method: 'POST', headers: { Authorization: `Bearer ${writerKey}` }, body: huge,
  })).status, 413);
  target.shift(5 * 60_000 + 1);
  assert.equal((await target.post('settle', { claim, snapshots })).status, 409);
  assert.equal((await target.post('claim')).status, 409);
  assert.equal(target.values.size, 0);
});

test('403 stops the collector, releases its claim and backs off before retrying', async () => {
  const target = fixture();
  const provider = upstream([new Response('challenge', { status: 403, headers: { 'cf-mitigated': 'challenge' } })]);
  assert.equal(await runCollector(target, provider), 'throttled');
  assert.equal(provider.calls.length, 1);
  assert.equal(target.values.size, 0);
  target.shift(3_600_000 - 1);
  const blocked = upstream();
  assert.equal(await runCollector(target, blocked), 'blocked');
  assert.equal(blocked.calls.length, 0);
  target.shift(1);
  await target.claim();
});

test('an incomplete non-throttled batch publishes nothing and releases its claim', async () => {
  const target = fixture();
  const provider = upstream([undefined, new Response(null, { status: 503 })]);
  assert.equal(await runCollector(target, provider), 'incomplete');
  assert.equal(target.values.size, 0);
  await target.claim();
});
