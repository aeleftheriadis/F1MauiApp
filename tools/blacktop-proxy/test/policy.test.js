import test from 'node:test';
import assert from 'node:assert/strict';
import { resolveRoute, monthKey, sameToken, pickMeeting, LIFETIMES, MONTHLY_LIMIT } from '../src/policy.js';

const q = (s) => new URLSearchParams(s);

test('events route accepts a year and carries it as a validated parameter', () => {
  const route = resolveRoute('/f1/events', q('year=2026'));
  assert.equal(route.kind, 'blacktopEvents');
  assert.deepEqual(route.params, { year: '2026' });
  assert.equal(route.key, 'events:2026');
  assert.equal(route.ttl, 21600);
});

test('events route rejects a missing or malformed year', () => {
  assert.equal(resolveRoute('/f1/events', q('')).status, 400);
  assert.equal(resolveRoute('/f1/events', q('year=latest')).status, 400);
  assert.equal(resolveRoute('/f1/events', q('year=26')).status, 400);
});

test('results route never lets a caller steer the upstream path', () => {
  const ok = resolveRoute('/f1/results', q('event=abc-123&session=def-456'));
  assert.deepEqual(ok.params, { event: 'abc-123', session: 'def-456' });
  assert.equal(ok.key, 'results:abc-123:def-456');

  for (const evil of ['../../admin', 'a/b', 'a b', '', 'x'.repeat(65), 'a?b=c']) {
    const route = resolveRoute('/f1/results', q(`event=${encodeURIComponent(evil)}&session=abc`));
    assert.equal(route.status, 400, `event=${evil} should be refused`);
  }
});

test('nothing outside the allowlist resolves', () => {
  for (const path of ['/', '/v1/formula1/events', '/f1/telemetry', '/f1/live/timing', '/f1/events/../teams']) {
    assert.equal(resolveRoute(path, q('')), null, `${path} should not route`);
  }
});

test('health needs no cache lifetime', () => {
  const route = resolveRoute('/health', q(''));
  assert.equal(route.kind, 'health');
  assert.equal(route.ttl, 0);
});

test('standings and drivers carry the lifetimes the budget arithmetic assumes', () => {
  assert.equal(resolveRoute('/f1/standings/drivers', q('')).ttl, 3600);
  assert.equal(resolveRoute('/f1/drivers', q('')).ttl, 86400);
  assert.equal(resolveRoute('/f1/results', q('event=a&session=b')).ttl, 900);
});

test('monthKey buckets by UTC month', () => {
  assert.equal(monthKey(new Date('2026-11-28T23:59:59Z')), 'quota:2026-11');
  assert.equal(monthKey(new Date('2026-12-01T00:00:00Z')), 'quota:2026-12');
});

test('sameToken matches only an identical token, and never an empty one for a set token', async () => {
  assert.equal(await sameToken('secret', 'secret'), true);
  assert.equal(await sameToken('secret', 'secreT'), false);
  assert.equal(await sameToken('', ''), true);
  assert.equal(await sameToken('', 'secret'), false);
  assert.equal(await sameToken('secret', ''), false);
});

test('the monthly ceiling leaves room under the plan', () => {
  assert.ok(MONTHLY_LIMIT < 7500, 'must stop before the provider does');
});

test('aggregates resolve to one server-side composition each', () => {
  const weekend = resolveRoute('/v1/weekend', q('year=2026'));
  assert.equal(weekend.kind, 'weekend');
  assert.deepEqual(weekend.params, { year: '2026' });

  const race = resolveRoute('/v1/race', q('year=2026&round=23'));
  assert.equal(race.kind, 'race');
  assert.equal(race.params.round, '23');

  const standings = resolveRoute('/v1/standings', q('year=2026&kind=teams'));
  assert.equal(standings.kind, 'standings');
  assert.equal(resolveRoute('/v1/standings', q('year=2026&kind=both')).status, 400);
});

test('aggregate lifetimes are the ones the budget arithmetic depends on', () => {
  assert.equal(LIFETIMES.weekendOpenF1, 300);
  assert.equal(LIFETIMES.weekendBlacktop, 1800);
  assert.equal(LIFETIMES.calendar, 21600);
  assert.equal(LIFETIMES.standings, 3600);
});

test('a shared cache serves users, so the daily cost is per TTL and not per user', () => {
  // 100 users in a day, one weekend aggregate, refreshed every 5 minutes while a session is live.
  const refreshesPerDay = (24 * 60) / (LIFETIMES.weekendOpenF1 / 60);
  assert.ok(refreshesPerDay <= 288, 'a 5-minute lifetime is at most 288 fetches a day');
  // and the Blacktop fallback, at 30 minutes, stays far under the 250/day monthly budget spread.
  assert.ok((24 * 60) / (LIFETIMES.weekendBlacktop / 60) <= 48);
});

test('pickMeeting: running round first, then next, then last with a schedule', () => {
  const rounds = [
    { name: 'R1', startsOn: '2026-03-01', endsOn: '2026-03-03', sessions: [] },
    { name: 'R2', startsOn: '2026-11-27', endsOn: '2026-11-29', sessions: [1, 2, 3] },
    { name: 'R3', startsOn: '2026-12-04', endsOn: '2026-12-06', sessions: [1, 2, 3] },
  ];
  assert.equal(pickMeeting(rounds, '2026-11-28').name, 'R2');
  assert.equal(pickMeeting(rounds, '2026-11-30').name, 'R3');
  assert.equal(pickMeeting(rounds, '2027-02-01').name, 'R3');
  assert.equal(pickMeeting([], '2026-11-28'), null);
});
