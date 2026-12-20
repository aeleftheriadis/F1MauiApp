import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { test } from 'node:test';
import worker, { readSnapshot, refreshSnapshots } from '../src/index.js';
import { cooldownUntil } from '../src/policy.js';
import { runGatedRefresh } from '../src/refresh-gate.js';

const now = new Date('2024-12-10T00:00:00Z');
const hour = 3600_000;
const root = 'https://cache.test/v1';
const calendar = '2024/calendar';
const standings = '2024/standings';
const result = '2024/4/classification';
const source = { circuitId: 'bahrain', circuitName: 'Bahrain' };
const driver = { driverId: 'verstappen', givenName: 'Max', familyName: 'Verstappen' };
const constructor = { constructorId: 'red_bull', name: 'Red Bull' };
const race = (round, date = '2024-03-02', season = '2024') => ({
  season, round: String(round), date, time: '15:00:00Z', Circuit: source, raceName: 'Grand Prix',
});
const raceBody = (races, season = '2024') => JSON.stringify({
  MRData: { total: String(races.length), RaceTable: { season: season ?? undefined, Races: races } },
});
const table = (kind, round = '4') => JSON.stringify({ MRData: {
  total: '1', StandingsTable: { StandingsLists: [{ season: '2024', round, [kind]: [
    { position: '1', points: '25', wins: '1', Driver: driver, Constructor: constructor, Constructors: [constructor] },
  ] }] },
} });
const classification = (round) => raceBody([{ ...race(round), Results: [{ position: '1', Driver: driver, Constructor: constructor }] }]);
const snapshot = (age = 0, bodies = ['{}'], rounds = undefined) => ({
  fetchedAt: new Date(+now - age).toISOString(), bodies, ...(rounds ? { rounds } : {}),
});

function memory(entries = []) {
  const records = new Map(entries);
  return {
    records,
    async get(key) { return records.get(key) ?? null; },
    async put(key, value) { records.set(key, JSON.parse(value)); },
  };
}

function upstream(replies) {
  const calls = [];
  return {
    calls,
    async fetch(url, options) {
      assert.equal(new URL(url).origin, 'https://api.jolpi.ca');
      assert.equal(options.redirect, 'manual');
      const path = new URL(url).pathname.replace('/ergast/f1/', '');
      calls.push(path);
      assert.ok(replies.has(path), `unexpected upstream URL ${path}`);
      const value = replies.get(path);
      return value instanceof Response ? value : new Response(value);
    },
  };
}

const noWait = () => Promise.resolve();
const serve = (kv, suffix, method = 'GET') => readSnapshot(new Request(`${root}/${suffix}`, { method }), kv, now);
const throttled = (retry = '7200') => new Response(null, { status: 429, headers: { 'Retry-After': retry } });

function coordinatorStorage() {
  const records = new Map();
  return {
    records,
    async get(key) { return records.get(key); },
    async put(key, value) { records.set(key, value); },
  };
}

function coordinator(storage, kv, fetchUpstream) {
  let blocked = Promise.resolve();
  const ctx = {
    storage,
    blockConcurrencyWhile(callback) {
      const task = blocked.then(callback);
      blocked = task.catch(() => {});
      return task;
    },
  };
  return (time, clock = () => time) => runGatedRefresh(ctx, () => refreshSnapshots(kv, fetchUpstream, time, noWait, clock), clock);
}

const firstKey = Buffer.alloc(32, 1).toString('base64url');
const secondKey = Buffer.alloc(32, 2).toString('base64url');
const allowlist = (...keys) => JSON.stringify(keys.map(key => createHash('sha256').update(key).digest('hex')));
const http = (env, header, path = 'calendar', method = 'GET') => worker.fetch(
  new Request(`${root}/${new Date().getUTCFullYear()}/${path}`, {
    method, headers: header === undefined ? {} : { Authorization: header },
  }), env);

test('HTTP rejects missing, malformed, unknown and revoked keys before reading KV', async (t) => {
  const get = t.mock.fn(async () => null);
  const env = { JOLPICA_CACHE: { get }, JOLPICA_ALPHA_KEY_DIGESTS: allowlist(secondKey) };
  for (const header of [undefined, 'Basic abc', 'Bearer wrong', `Bearer ${firstKey}`, `Bearer ${'A'.repeat(200)}`]) {
    const response = await http(env, header);
    assert.equal(response.status, 401);
    assert.equal(response.headers.get('Cache-Control'), 'no-store');
  }
  assert.equal(get.mock.callCount(), 0);
});

test('invalid key digest configuration denies HTTP access before reading KV', async (t) => {
  const get = t.mock.fn(async () => null);
  for (const config of [undefined, '{', '{}', '[]', '[false]', JSON.stringify(['a'.repeat(64), 'invalid'])]) {
    const env = { JOLPICA_CACHE: { get }, JOLPICA_ALPHA_KEY_DIGESTS: config };
    assert.equal((await http(env, `Bearer ${firstKey}`)).status, 503);
  }
  assert.equal(get.mock.callCount(), 0);
});

test('enrolled keys read the existing snapshot and can be revoked independently', async () => {
  const value = { fetchedAt: new Date().toISOString(), bodies: ['{}'] };
  const env = { JOLPICA_CACHE: { get: async () => value }, JOLPICA_ALPHA_KEY_DIGESTS: allowlist(firstKey, secondKey) };
  for (const key of [firstKey, secondKey]) {
    const hit = await http(env, `Bearer ${key}`);
    assert.equal(hit.status, 200);
    assert.deepEqual(await hit.json(), value);
    assert.match(hit.headers.get('Link'), /creativecommons\.org/);
  }
  env.JOLPICA_ALPHA_KEY_DIGESTS = allowlist(secondKey);
  assert.equal((await http(env, `Bearer ${firstKey}`)).status, 401);
  assert.equal((await http(env, `Bearer ${secondKey}`)).status, 200);
});

test('HTTP reads never fetch upstream or trigger refresh', async (t) => {
  const liveYear = new Date().getUTCFullYear();
  const kv = memory([[`${liveYear}/calendar`, { fetchedAt: new Date().toISOString(), bodies: ['{}'], rounds: [] }]]);
  const fetchSpy = t.mock.method(globalThis, 'fetch', () => { throw new Error('HTTP reads cannot refresh'); });
  const env = { JOLPICA_CACHE: kv, JOLPICA_ALPHA_KEY_DIGESTS: allowlist(firstKey) };
  const auth = `Bearer ${firstKey}`;
  assert.equal((await http(env, auth)).status, 200);
  assert.equal((await http(env, auth, 'standings')).status, 404);
  assert.equal((await http(env, auth, 'calendar?refresh=1')).status, 404);
  assert.equal((await http(env, auth, 'calendar', 'POST')).status, 405);
  assert.equal(fetchSpy.mock.callCount(), 0);
  assert.equal((await serve({ get: async () => { throw new Error('KV down'); } }, calendar)).status, 503);
});

 test('snapshotFreshnessBoundary', async () => {
  const almostExpired = snapshot(72 * hour - 1, ['{}'], [4]);
  const kv = memory([[calendar, almostExpired], [result, snapshot(72 * hour)]]);
  const hit = await serve(kv, calendar);
  assert.equal(hit.status, 200);
  assert.equal(hit.headers.get('Cache-Control'), 'no-store');
  assert.match(hit.headers.get('Link'), /creativecommons\.org/);
  assert.deepEqual(await hit.json(), { fetchedAt: almostExpired.fetchedAt, bodies: ['{}'] });
  assert.equal((await serve(kv, result)).status, 404);
  assert.equal((await serve(kv, '2023/calendar')).status, 404);
 });

 test('failedRefreshPreservesSnapshot', async () => {
  for (const invalid of [raceBody([]), raceBody([race(4, '2024-03-02', '2023')]), '{', 'x'.repeat(256 * 1024 + 1), new Response('', { status: 503 })]) {
    const good = snapshot(hour, ['unchanged'], []);
    const kv = memory([[calendar, good]]);
    const api = upstream(new Map([
      ['2024.json', invalid],
      ['2024/driverStandings.json', table('DriverStandings')],
      ['2024/constructorStandings.json', table('ConstructorStandings')],
    ]));
    await refreshSnapshots(kv, api.fetch, now, noWait);
    assert.deepEqual(kv.records.get(calendar), good);
  }
  const retained = snapshot(hour, [classification(4)]);
  const kv = memory([[calendar, snapshot(hour, [raceBody([race(4)])], [4])], [result, retained]]);
  const api = upstream(new Map([
    ['2024.json', new Response('', { status: 503 })],
    ['2024/driverStandings.json', table('DriverStandings')],
    ['2024/constructorStandings.json', table('ConstructorStandings')],
    ['2024/4/results.json', classification(3)],
  ]));
  await refreshSnapshots(kv, api.fetch, now, noWait);
  assert.equal(api.calls.at(-1), '2024/4/results.json');
  assert.deepEqual(kv.records.get(result), retained);
 });

test('refresh ignores redirects and still publishes a valid calendar', async () => {
  const kv = memory();
  const target = new URL('https://redirect.test/unexpected');
  const api = upstream(new Map([
    ['2024.json', raceBody([race(4, '2024-12-11')])],
    ['2024/driverStandings.json', new Response(table('DriverStandings'), {
      status: 302, headers: { Location: target.href },
    })],
    ['2024/constructorStandings.json', table('ConstructorStandings')],
  ]));
  await refreshSnapshots(kv, api.fetch, now, noWait);
  assert.deepEqual(api.calls, ['2024.json', '2024/driverStandings.json', '2024/constructorStandings.json']);
  assert.equal((await serve(kv, calendar)).status, 200);
  assert.equal((await serve(kv, standings)).status, 404);
});

test('refresh reports why the calendar was not cached without logging provider data', async (t) => {
  const warn = t.mock.method(console, 'warn', () => {});
  for (const [response, expected] of [
    [new Response('private response body', { status: 403 }), ['Jolpica refresh upstream HTTP status', '2024.json?limit=30', 403]],
    [new Response('not json'), ['Jolpica refresh upstream body unreadable', '2024.json?limit=30']],
    [new Response(raceBody([])), ['Jolpica refresh calendar payload invalid']],
  ]) {
    const kv = memory();
    const api = upstream(new Map([
      ['2024.json', response],
      ['2024/driverStandings.json', table('DriverStandings')],
      ['2024/constructorStandings.json', table('ConstructorStandings')],
    ]));
    await refreshSnapshots(kv, api.fetch, now, noWait);
    assert.equal((await serve(kv, calendar)).status, 404);
    assert.deepEqual(warn.mock.calls.map(call => call.arguments), [expected]);
    warn.mock.resetCalls();
  }
});

test('forbiddenUpstreamStopsRefreshAndReturnsBackoff', async () => {
  const kv = memory();
  const api = upstream(new Map([
    ['2024.json', new Response('private response body', { status: 403, headers: { 'cf-mitigated': 'challenge' } })],
  ]));
  const notBefore = await refreshSnapshots(kv, api.fetch, now, noWait);
  assert.deepEqual(api.calls, ['2024.json']);
  assert.ok(notBefore >= +now + 3600_000);
  assert.equal(kv.records.size, 0);
});

test('calendarRefreshRejectsMissingOrMismatchedTableSeason', async () => {
  for (const season of [null, '2023']) {
    const good = snapshot(hour, [raceBody([race(4)])], []);
    const kv = memory([[calendar, good]]);
    const api = upstream(new Map([
      ['2024.json', raceBody([race(4, '2024-12-11')], season)],
      ['2024/driverStandings.json', table('DriverStandings')],
      ['2024/constructorStandings.json', table('ConstructorStandings')],
    ]));
    await refreshSnapshots(kv, api.fetch, now, noWait);
    assert.deepEqual(await (await serve(kv, calendar)).json(), { fetchedAt: good.fetchedAt, bodies: good.bodies });
  }
});

 test('standingsRefreshIsAtomic', async () => {
  for (const second of [new Response('', { status: 503 }), table('ConstructorStandings', '3')]) {
    const good = snapshot(hour, ['driver old', 'constructor old']);
    const kv = memory([[standings, good]]);
    const api = upstream(new Map([
      ['2024.json', raceBody([race(4, '2024-12-11')])],
      ['2024/driverStandings.json', table('DriverStandings')],
      ['2024/constructorStandings.json', second],
    ]));
    await refreshSnapshots(kv, api.fetch, now, noWait);
    assert.deepEqual(kv.records.get(standings), good);
  }
 });

test('runGatedRefresh persists Retry-After across instances and admits at the exact deadline', async () => {
  for (const retry of ['7200', 'Tue, 10 Dec 2024 02:00:00 GMT', 'Tuesday, 10-Dec-24 02:00:00 GMT', 'Tue Dec 10 02:00:00 2024']) {
    const kv = memory();
    const storage = coordinatorStorage();
    let upstreamCalls = 0;
    const fetchUpstream = async () => { upstreamCalls++; return throttled(retry); };
    await coordinator(storage, kv, fetchUpstream)(now);
    const restarted = coordinator(storage, kv, fetchUpstream);
    await restarted(new Date(+now + hour));
    assert.equal(upstreamCalls, 1);
    await restarted(new Date(+now + 2 * hour));
    assert.equal(upstreamCalls, 2);
    assert.equal(kv.records.size, 0, 'cooldown is not snapshot data');
  }
});

test('runGatedRefresh persists Retry-After even if the 429 body is errored', async () => {
  const kv = memory();
  const storage = coordinatorStorage();
  let upstreamCalls = 0;
  const fetchUpstream = async () => {
    if (++upstreamCalls > 1) return throttled();
    const body = new ReadableStream({ start(controller) { controller.error(new Error('429 body errored')); } });
    return new Response(body, { status: 429, headers: { 'Retry-After': '7200' } });
  };
  await coordinator(storage, kv, fetchUpstream)(now);
  const restarted = coordinator(storage, kv, fetchUpstream);
  await restarted(new Date(+now + hour));
  assert.equal(upstreamCalls, 1);
  await restarted(new Date(+now + 2 * hour));
  assert.equal(upstreamCalls, 2);
});

test('runGatedRefresh measures delayed Retry-After from response receipt', async () => {
  const kv = memory();
  const storage = coordinatorStorage();
  const receipt = new Date(+now + 1500);
  let time = now;
  let upstreamCalls = 0;
  const fetchUpstream = async () => {
    upstreamCalls++;
    await Promise.resolve();
    time = receipt;
    return throttled();
  };
  await coordinator(storage, kv, fetchUpstream)(now, () => time);
  const restarted = coordinator(storage, kv, fetchUpstream);
  await restarted(new Date(+now + 2 * hour));
  assert.equal(upstreamCalls, 1, 'the deadline measured from start is too early');
  await restarted(new Date(+receipt + 2 * hour));
  assert.equal(upstreamCalls, 2);
});

test('runGatedRefresh awaits a rejected 429 settlement write and keeps pending on restart', async (t) => {
  const kv = memory();
  const storage = coordinatorStorage();
  const failure = new Error('settlement write failed');
  const put = storage.put;
  let writes = 0;
  t.mock.method(storage, 'put', async (key, value) => {
    if (++writes === 2) {
      await new Promise((resolve) => setImmediate(resolve));
      throw failure;
    }
    await put(key, value);
  });
  let upstreamCalls = 0;
  const fetchUpstream = async () => { upstreamCalls++; return throttled(); };
  const outcome = await coordinator(storage, kv, fetchUpstream)(now).catch((error) => error);
  await coordinator(storage, kv, fetchUpstream)(new Date(+now + hour));
  assert.equal(upstreamCalls, 1);
  assert.equal(outcome, failure);
  assert.deepEqual([...storage.records.values()], ['pending']);
});

test('runGatedRefresh does not admit a competing claim or hold the gate during fetch', async () => {
  let upstreamCalls = 0;
  const { promise: started, resolve: start } = Promise.withResolvers();
  const { promise: response, resolve: release } = Promise.withResolvers();
  const run = coordinator(coordinatorStorage(), memory(), () => {
    upstreamCalls++;
    start();
    return response;
  });
  const first = run(now);
  await started;
  let secondSettled = false;
  const second = run(now).then(() => { secondSettled = true; });
  try {
    await new Promise((resolve) => setImmediate(resolve));
    assert.equal(upstreamCalls, 1);
    assert.ok(secondSettled, 'the second claim can check pending while the first fetch is in flight');
  } finally {
    release(throttled());
    await Promise.all([first, second]);
  }
  assert.equal(upstreamCalls, 1);
});

test('runGatedRefresh fails closed when storage cannot be read or claimed', async (t) => {
  for (const operation of ['get', 'put']) {
    const storage = coordinatorStorage();
    const failure = new Error(`storage ${operation} failed`);
    t.mock.method(storage, operation, async () => { throw failure; });
    let upstreamCalls = 0;
    const outcome = await coordinator(storage, memory(), async () => { upstreamCalls++; return throttled(); })(now)
      .catch((error) => error);
    assert.equal(upstreamCalls, 0, operation);
    assert.equal(outcome, failure);
  }
});

test('runGatedRefresh rejects corrupt stored state', async () => {
  for (const state of [null, 'ready', -1, Infinity, NaN]) {
    const storage = { async get() { return state; } };
    let upstreamCalls = 0;
    const outcome = await coordinator(storage, memory(), async () => { upstreamCalls++; return throttled(); })(now)
      .catch((error) => error);
    assert.equal(upstreamCalls, 0);
    assert.match(outcome?.message ?? '', /invalid refresh gate state/i);
  }
});

test('scheduled fails closed without its coordinator binding', async (t) => {
  const fetchSpy = t.mock.method(globalThis, 'fetch', async () => throttled());
  let pending;
  let outcome;
  try {
    worker.scheduled({}, { JOLPICA_CACHE: memory() }, { waitUntil(task) { pending = task; } });
    await pending;
  } catch (error) {
    outcome = error;
  }
  assert.equal(fetchSpy.mock.callCount(), 0);
  assert.match(outcome?.message ?? '', /JOLPICA_REFRESH/);
});

test('retryAfterRejectsNonHttpDates', () => {
  for (const value of [null, '2024-12-09', '2024-12-10T02:00:00Z', 'Fri, 09 Dec 2024 08:00:00 GMT']) {
    assert.equal(cooldownUntil(value, now), Date.parse('2024-12-10T01:00:00Z'));
  }
});

test('retryAfterInterpretsObsoleteYearsRelativeToReceipt', () => {
  assert.equal(cooldownUntil('Friday, 10-Dec-60 02:00:00 GMT', now), Date.parse('2060-12-10T02:00:00Z'));
  assert.equal(cooldownUntil('Friday, 10-Dec-76 02:00:00 GMT', now), Date.parse('2024-12-10T00:01:00Z'));
});

 test('refreshIsBoundedAcrossSeasonRollover', async () => {
  const kv = memory([['2023/calendar', snapshot(0, ['{}'], [1])], ['2024/1/classification', snapshot(0, ['old'])]]);
  const races = [race(1), race(2), race(3), race(4), race(5, '2024-12-11')];
  const bodies = [table('DriverStandings'), table('ConstructorStandings')];
  const api = upstream(new Map([
    ['2024.json', raceBody(races)], ['2024/driverStandings.json', bodies[0]], ['2024/constructorStandings.json', bodies[1]],
    ...[2, 3, 4].map((round) => [`2024/${round}/results.json`, classification(round)]),
  ]));
  let delays = 0;
  const notBefore = await refreshSnapshots(kv, api.fetch, now, async (ms) => { assert.equal(ms, 1000); delays++; });
  assert.equal(notBefore, 0);
  assert.deepEqual(api.calls, ['2024.json', '2024/driverStandings.json', '2024/constructorStandings.json', '2024/4/results.json', '2024/3/results.json', '2024/2/results.json']);
  assert.equal(delays, 5);
  assert.deepEqual((await (await serve(kv, standings)).json()).bodies, bodies);
  assert.deepEqual((await (await serve(kv, result)).json()).bodies, [classification(4)]);
  for (const route of ['2023/calendar', '2024/1/classification', '2024/5/classification', '2024/004/classification']) {
    assert.equal((await serve(kv, route)).status, 404);
  }
 });
