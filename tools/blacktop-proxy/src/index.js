/**
 * One API in front of three providers, with a shared cache.
 *
 * Why one API: the app should not know that a timetable currently comes from Blacktop and a classification from
 * Jolpica. It asks for a weekend and is told, in the answer, which provider supplied it and whether telemetry exists.
 *
 * Why a cache: it is the only way the free tiers serve more than one user. Each aggregate is cached for its lifetime
 * (see policy.js), so a hundred clients in the same half hour cost one upstream fetch, and the monthly budgets of the
 * providers are spent on coverage rather than on repetition. It also absorbs an outage: when every provider refuses,
 * the last good answer is served with `x-cache: STALE` and a `warning` header, because a stale timetable beats an
 * error page during a race weekend.
 *
 * Secrets (never committed): BLACKTOP_KEY, PROXY_TOKEN. Nothing else is needed - OpenF1 and Jolpica are anonymous.
 */

import { resolveRoute, sameToken, monthKey, pickMeeting, MONTHLY_LIMIT } from './policy.js';

const OPENF1 = 'https://api.openf1.org/v1/';
const JOLPICA = 'https://api.jolpi.ca/ergast/f1/';
const BLACKTOP = 'https://api.ocblacktop.com/v1/';

export default {
  /** @param {Request} request @param {object} env */
  async fetch(request, env) {
    const url = new URL(request.url);

    if (request.method !== 'GET') return json({ error: 'only GET' }, 405);

    const route = resolveRoute(url.pathname, url.searchParams);
    if (route === null) return json({ error: 'no such route' }, 404);
    if (route.error) return json({ error: route.error }, route.status);
    if (route.kind === 'health') {
      return json({
        ok: true,
        aggregates: ['/v1/weekend?year=', '/v1/calendar?year=', '/v1/race?year=&round=', '/v1/standings?year=&kind='],
        provider: ['/f1/events?year=', '/f1/drivers', '/f1/teams', '/f1/standings/drivers', '/f1/standings/teams', '/f1/results?event=&session='],
      }, 200);
    }

    if (!env.PROXY_TOKEN) {
      return json({ error: 'not configured: set PROXY_TOKEN as a secret' }, 503);
    }
    if (!(await sameToken(request.headers.get('x-proxy-token') ?? '', env.PROXY_TOKEN))) {
      return json({ error: 'unauthorized' }, 401);
    }

    const cached = await env.BLACKTOP_CACHE.get(route.key);
    if (cached !== null) return payload(cached, 'HIT');

    const composed = await compose(route, env);

    if (composed.ok) {
      await env.BLACKTOP_CACHE.put(route.key, composed.body, { expirationTtl: route.ttl });
      await env.BLACKTOP_CACHE.put(`last:${route.key}`, composed.body);
      return payload(composed.body, 'MISS');
    }

    // Every provider refused. Serve the last good answer, labelled, rather than an error the app would have to invent
    // words for during the one weekend it matters.
    const lastGood = await env.BLACKTOP_CACHE.get(`last:${route.key}`);
    if (lastGood !== null) {
      return new Response(lastGood, {
        status: 200,
        headers: {
          'content-type': 'application/json; charset=utf-8',
          'x-cache': 'STALE',
          warning: `110 - "response is stale: ${composed.reason}"`,
        },
      });
    }

    return json({ error: composed.reason }, composed.status ?? 502);
  },
};

/**
 * Builds the answer for one route, spending provider requests only where they pay.
 * @returns {Promise<{ok: boolean, body?: string, reason?: string, status?: number}>}
 */
async function compose(route, env) {
  switch (route.kind) {
    case 'weekend': {
      const year = route.params.year;

      // OpenF1 first: it is the only source whose session ids unlock telemetry. It answers 401 all through a live
      // session, which is exactly when this matters, so the fallback below is not a rare path.
      const sessions = await countUpstream(env, `${OPENF1}sessions?year=${year}`, 'x-openf1-calls');
      if (sessions.ok) {
        const timetable = timetableFromOpenF1(await sessions.value, year);
        if (timetable) return { ok: true, body: JSON.stringify(timetable) };
      }

      if (env.BLACKTOP_KEY) {
        const events = await countUpstream(env, `${BLACKTOP}formula1/events?year=${year}&limit=100`, 'x-blacktop-calls', env.BLACKTOP_KEY);
        if (events.ok) {
          const timetable = timetableFromBlacktop(await events.value);
          if (timetable) return { ok: true, body: JSON.stringify(timetable) };
          return { ok: false, reason: 'no published round has a session schedule', status: 204 };
        }
        return { ok: false, reason: `OpenF1 and Blacktop both refused: ${events.reason}`, status: 502 };
      }

      return {
        ok: false,
        reason: sessions.reason ?? 'no timetable source answered',
        status: 502,
      };
    }

    case 'calendar': {
      const loaded = await countUpstream(env, `${JOLPICA}${route.params.year}.json`);
      if (!loaded.ok) return { ok: false, reason: loaded.reason, status: 502 };
      const rounds = (loaded.value?.MRData?.RaceTable?.Races ?? []).map((race) => ({
        round: Number(race.round),
        name: race.raceName,
        date: race.date,
        time: race.time ?? null,
        circuit: { id: race.Circuit?.circuitId, name: race.Circuit?.circuitName, country: race.Circuit?.Location?.country },
      }));
      return { ok: true, body: JSON.stringify({ source: 'Jolpica', year: Number(route.params.year), rounds }) };
    }

    case 'race': {
      const loaded = await countUpstream(env, `${JOLPICA}${route.params.year}/${route.params.round}/results.json?limit=100`);
      if (!loaded.ok) return { ok: false, reason: loaded.reason, status: 502 };
      const race = loaded.value?.MRData?.RaceTable?.Races?.[0];
      const results = (race?.Results ?? []).map((row) => ({
        position: Number(row.position),
        driver: `${row.Driver?.givenName ?? ''} ${row.Driver?.familyName ?? ''}`.trim(),
        code: row.Driver?.code ?? null,
        team: row.Constructor?.name ?? null,
        grid: Number(row.grid ?? 0),
        laps: Number(row.laps ?? 0),
        status: row.status ?? null,
        points: Number(row.points ?? 0),
        fastestLap: row.FastestLap?.Time?.time ?? null,
      }));
      return { ok: true, body: JSON.stringify({ source: 'Jolpica', race: race?.raceName ?? null, results }) };
    }

    case 'standings': {
      const kind = route.params.kind ?? 'drivers';
      const year = route.params.year;
      const path = kind === 'teams'
        ? `${JOLPICA}${year}/constructorStandings.json`
        : `${JOLPICA}${year}/driverStandings.json`;
      const loaded = await countUpstream(env, path);
      if (!loaded.ok) return { ok: false, reason: loaded.reason, status: 502 };
      const list = kind === 'teams'
        ? loaded.value?.MRData?.StandingsTable?.StandingsLists?.[0]?.ConstructorStandings ?? []
        : loaded.value?.MRData?.StandingsTable?.StandingsLists?.[0]?.DriverStandings ?? [];
      const rows = list.map((entry) => ({
        position: Number(entry.position),
        points: Number(entry.points ?? 0),
        name: kind === 'teams'
          ? entry.Constructor?.name
          : `${entry.Driver?.givenName ?? ''} ${entry.Driver?.familyName ?? ''}`.trim(),
      }));
      return { ok: true, body: JSON.stringify({ source: 'Jolpica', year: Number(year), kind, rows }) };
    }

    // ---- provider passthrough ------------------------------------------------------------------------------
    case 'blacktopEvents': {
      const loaded = await blacktop(env, `formula1/events?year=${route.params.year}&limit=100`);
      return loaded.ok
        ? { ok: true, body: JSON.stringify(loaded.value) }
        : { ok: false, reason: loaded.reason, status: loaded.status };
    }

    case 'drivers':
    case 'teams':
      {
        const loaded = await blacktop(env, `formula1/${route.kind}`);
        return loaded.ok
          ? { ok: true, body: JSON.stringify(loaded.value) }
          : { ok: false, reason: loaded.reason, status: loaded.status };
      }

    case 'results': {
      const loaded = await blacktop(
        env,
        `formula1/events/${route.params.event}/sessions/${route.params.session}/results`,
      );
      return loaded.ok
        ? { ok: true, body: JSON.stringify(loaded.value) }
        : { ok: false, reason: loaded.reason, status: loaded.status };
    }

    default:
      return { ok: false, reason: `unhandled route ${route.kind}`, status: 501 };
  }
}

/** OpenF1 timetable: sessions grouped into their meeting, with the ids the telemetry screens need. */
function timetableFromOpenF1(payload, year) {
  const sessions = Array.isArray(payload) ? payload : [];
  if (sessions.length === 0) return null;

  const byMeeting = new Map();
  for (const session of sessions) {
    if (!byMeeting.has(session.meeting_key)) byMeeting.set(session.meeting_key, []);
    byMeeting.get(session.meeting_key).push(session);
  }

  const rounds = [...byMeeting.entries()].map(([meetingKey, rows]) => ({
    meetingKey,
    name: rows[0].meeting_name ?? rows[0].location ?? 'Meeting',
    circuit: rows[0].location ?? rows[0].circuit_short_name ?? 'Circuit',
    country: rows[0].country_name ?? '',
    startsOn: (rows[0].date_start ?? '').slice(0, 10),
    endsOn: (rows[rows.length - 1].date_end ?? rows[rows.length - 1].date_start ?? '').slice(0, 10),
    sessions: rows.map((row) => ({
      sessionKey: row.session_key,
      name: row.session_name ?? row.session_type ?? 'Session',
      type: row.session_type ?? 'unknown',
      start: row.date_start,
      end: row.date_end,
    })),
  }));

  const today = new Date().toISOString().slice(0, 10);
  const chosen = pickMeeting(rounds, today);
  if (!chosen) return null;

  return {
    source: 'OpenF1',
    telemetry: true,
    year: Number(year),
    meeting: { name: chosen.name, circuit: chosen.circuit, country: chosen.country },
    sessions: chosen.sessions,
  };
}

/** Blacktop timetable: the same shape, with no session keys because that provider has none. */
function timetableFromBlacktop(payload) {
  const data = payload?.data ?? [];
  const rounds = data.map((event) => ({
    name: event.name,
    circuit: event.location?.name ?? 'Circuit',
    country: event.location?.country?.name ?? '',
    startsOn: event.dateStart,
    endsOn: event.dateEnd,
    sessions: (event.schedule ?? []).map((session) => ({
      sessionKey: null,
      name: session.name,
      type: session.type,
      start: session.startTime,
      // A session with no end is not a session with zero duration: null says "no window", as it does on the OpenF1 side.
      end: session.endTime ?? null,
    })),
  }));

  const today = new Date().toISOString().slice(0, 10);
  const chosen = pickMeeting(rounds, today);
  if (!chosen) return null;

  return {
    source: 'Blacktop',
    telemetry: false,
    meeting: { name: chosen.name, circuit: chosen.circuit, country: chosen.country },
    sessions: chosen.sessions,
  };
}

/** A provider call that counts against the monthly budget, because a request actually left the Worker. */
async function countUpstream(env, url, counterKey, apiKey) {
  const month = monthKey(new Date());
  const spent = Number(await env.BLACKTOP_CACHE.get(month)) || 0;
  if (counterKey && spent >= MONTHLY_LIMIT) {
    return { ok: false, reason: `monthly budget of ${MONTHLY_LIMIT} provider requests is spent`, status: 429 };
  }

  try {
    const response = await fetch(url, apiKey
      ? { headers: { 'x-api-key': apiKey, accept: 'application/json' } }
      : { headers: { accept: 'application/json' } });

    if (counterKey) await env.BLACKTOP_CACHE.put(month, String(spent + 1));

    if (!response.ok) return { ok: false, reason: `upstream ${response.status}`, status: response.status };

    const text = await response.text();
    try {
      return { ok: true, value: JSON.parse(text) };
    } catch {
      return { ok: false, reason: 'upstream did not answer with JSON', status: 502 };
    }
  } catch (error) {
    return { ok: false, reason: `upstream unreachable: ${error.message}`, status: 502 };
  }
}

/** Blacktop only: the keyed provider, so the budget counter always applies. */
const blacktop = (env, path) =>
  env.BLACKTOP_KEY
    ? countUpstream(env, `${BLACKTOP}${path}`, 'x-blacktop-calls', env.BLACKTOP_KEY)
    : Promise.resolve({ ok: false, reason: 'no Blacktop key configured', status: 503 });

function payload(body, cache) {
  return new Response(body, {
    status: 200,
    headers: { 'content-type': 'application/json; charset=utf-8', 'x-cache': cache },
  });
}

function json(value, status) {
  return new Response(JSON.stringify(value), {
    status,
    headers: { 'content-type': 'application/json; charset=utf-8' },
  });
}
