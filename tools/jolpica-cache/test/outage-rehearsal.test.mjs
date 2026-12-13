// From the repo root: node --test tools/jolpica-cache/test/outage-rehearsal.test.mjs
// Node 22+, no install, servers or network. This rehearses the Worker's cache-miss
// signal for direct fallback, not the app's fallback or a hosted rollback.
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { test } from 'node:test';
import worker, { refreshSnapshots } from '../src/index.js';
import { runGatedRefresh } from '../src/refresh-gate.js';

const season = '2026';
const filledAt = Date.parse(`${season}-03-08T00:00:00Z`);
const hour = 3600_000;
const race = {
  season, round: '1', raceName: 'Fixture race', date: `${season}-01-01`,
  time: '15:00:00Z', Circuit: { circuitId: 'fixture' },
};
const row = {
  position: '1', wins: '1', points: '25',
  Driver: { driverId: 'fixture-driver' }, Constructor: { constructorId: 'fixture-team' },
};
const body = (table) => JSON.stringify({ MRData: { total: '1', ...table } });
const raceTable = (entry) => body({ RaceTable: { season, Races: [entry] } });
const standingsTable = (kind) => body({ StandingsTable: {
  StandingsLists: [{ season, round: race.round, [kind]: [row] }],
} });
const snapshots = {
  calendar: [raceTable(race)],
  standings: [standingsTable('DriverStandings'), standingsTable('ConstructorStandings')],
  '1/classification': [raceTable({ ...race, Results: [row] })],
};
const fixtures = new Map([
  [`${season}.json?limit=30`, snapshots.calendar[0]],
  [`${season}/driverStandings.json?limit=100`, snapshots.standings[0]],
  [`${season}/constructorStandings.json?limit=100`, snapshots.standings[1]],
  [`${season}/1/results.json`, snapshots['1/classification'][0]],
].map(([path, json]) => [`https://api.jolpi.ca/ergast/f1/${path}`, json]));

test('Jolpica cold miss, scheduled fill, 503 retention and 72h miss without public upstream calls', async (t) => {
  t.mock.timers.enable({ apis: ['Date'], now: filledAt });
  let outage = false;
  const upstream = t.mock.method(globalThis, 'fetch', async (url) => outage
    ? new Response(null, { status: 503 })
    : new Response(fixtures.get(url), { status: fixtures.has(url) ? 200 : 404 }));
  const requestedUrls = () => upstream.mock.calls.map((call) => call.arguments[0]);
  const scheduledUrls = [...fixtures.keys()];

  // Keep the records past TTL to exercise the Worker's own age check.
  const records = new Map();
  const env = { JOLPICA_CACHE: {
    async get(key) { return records.get(key) ?? null; },
    async put(key, value, { expirationTtl }) {
      assert.equal(expirationTtl, 72 * 3600, key);
      records.set(key, JSON.parse(value));
    },
  } };
  const gateRecords = new Map();
  const gateCtx = {
    storage: {
      async get(key) { return gateRecords.get(key); },
      async put(key, value) { gateRecords.set(key, value); },
    },
    blockConcurrencyWhile(callback) { return callback(); },
  };
  const clock = () => new Date();
  const getByName = t.mock.fn((name) => {
    assert.equal(name, 'jolpica-refresh');
    return { run: () => runGatedRefresh(gateCtx, () => refreshSnapshots(env.JOLPICA_CACHE, fetch, clock(), undefined, clock), clock) };
  });
  env.JOLPICA_REFRESH = { getByName };
  const scheduled = async () => {
    const waitUntil = t.mock.fn();
    worker.scheduled({}, env, { waitUntil });
    assert.equal(waitUntil.mock.callCount(), 1);
    await waitUntil.mock.calls[0].arguments[0];
  };
  const key = Buffer.alloc(32, 1).toString('base64url');
  const read = (route) => worker.fetch(new Request(`https://cache.test/v1/${season}/${route}`, {
    headers: { Authorization: `Bearer ${key}` },
  }), { JOLPICA_CACHE: env.JOLPICA_CACHE, JOLPICA_ALPHA_KEY_DIGESTS: JSON.stringify([createHash('sha256').update(key).digest('hex')]) });
  const expectMisses = async () => {
    for (const route of Object.keys(snapshots)) {
      const response = await read(route);
      assert.equal(response.status, 404, route);
      assert.equal(await response.text(), 'cache miss', route);
    }
  };
  const expectHits = async () => {
    for (const [route, bodies] of Object.entries(snapshots)) {
      const response = await read(route);
      assert.equal(response.status, 200, route);
      assert.deepEqual(await response.json(), { fetchedAt: new Date(filledAt).toISOString(), bodies }, route);
    }
  };

  await expectMisses();
  assert.equal(upstream.mock.callCount(), 0);

  await scheduled();
  assert.equal(getByName.mock.callCount(), 1);
  assert.deepEqual(requestedUrls(), scheduledUrls);
  await expectHits();
  assert.equal(upstream.mock.callCount(), scheduledUrls.length);

  outage = true;
  t.mock.timers.setTime(filledAt + 2 * hour);
  await scheduled();
  assert.deepEqual(requestedUrls(), [...scheduledUrls, ...scheduledUrls]);
  await expectHits();

  t.mock.timers.setTime(filledAt + 72 * hour - 1);
  await expectHits();
  t.mock.timers.setTime(filledAt + 72 * hour);
  await expectMisses();
  assert.equal(upstream.mock.callCount(), 2 * scheduledUrls.length);
});
