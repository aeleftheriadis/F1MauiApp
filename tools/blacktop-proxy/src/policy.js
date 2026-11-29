/**
 * Routing and lifetimes for the gateway: one public API in front of OpenF1, Jolpica and Blacktop.
 *
 * Two kinds of route:
 *   - aggregates ("/v1/...") compose several upstreams server-side and answer with provenance, so the app makes one
 *     request and is told which provider supplied the data;
 *   - provider routes ("/f1/...") stay as a narrow passthrough for the screens that want Blacktop directly.
 *
 * Lifetimes are the whole reason this exists. The gateway caches what it composes, so one fetch serves every user for
 * the length of the TTL; on Blacktop's 7 500/month (250/day) plan that is the difference between one user and many.
 * A ten-minute TTL on three endpoints would be 432 requests/day before a second user appears.
 */

/** Cache lifetime per aggregate, in seconds. */
const TTL = {
  weekendOpenF1: 5 * 60, // telemetry-capable; short because session state changes during a race weekend
  weekendBlacktop: 30 * 60, // timetable only; times do not move
  calendar: 6 * 60 * 60,
  race: 30 * 60,
  standings: 60 * 60,
  blacktopEvents: 6 * 60 * 60,
  drivers: 24 * 60 * 60,
  teams: 24 * 60 * 60,
  results: 15 * 60,
};

const ID = /^[A-Za-z0-9_-]{1,64}$/;
const YEAR = /^(19|20|21)\d{2}$/;
const ROUND = /^([0-9]|[12][0-9]|3[0-9])$/;

/**
 * @typedef {{kind: string, key: string, ttl: number, params?: Record<string, string>}
 *   | {error: string, status: number}
 *   | null} Route
 */

/**
 * Resolves a public route.
 * @param {string} pathname
 * @param {URLSearchParams} search
 * @returns {Route}
 */
export function resolveRoute(pathname, search) {
  switch (pathname) {
    case '/health':
      return { kind: 'health', key: 'health', ttl: 0 };

    // ---- aggregates: one request, server-side composition ------------------------------------------------
    case '/v1/weekend': {
      const year = search.get('year');
      if (!year || !YEAR.test(year)) return { error: 'year must be a four-digit year', status: 400 };
      return { kind: 'weekend', key: `weekend:${year}`, ttl: TTL.weekendOpenF1, params: { year } };
    }

    case '/v1/calendar': {
      const year = search.get('year');
      if (!year || !YEAR.test(year)) return { error: 'year must be a four-digit year', status: 400 };
      return { kind: 'calendar', key: `calendar:${year}`, ttl: TTL.calendar, params: { year } };
    }

    case '/v1/race': {
      const year = search.get('year');
      const round = search.get('round');
      if (!year || !YEAR.test(year)) return { error: 'year must be a four-digit year', status: 400 };
      if (!round || !ROUND.test(round)) return { error: 'round must be 0-39', status: 400 };
      return { kind: 'race', key: `race:${year}:${round}`, ttl: TTL.race, params: { year, round } };
    }

    case '/v1/standings': {
      const year = search.get('year');
      const kind = search.get('kind') ?? 'drivers';
      if (!year || !YEAR.test(year)) return { error: 'year must be a four-digit year', status: 400 };
      if (kind !== 'drivers' && kind !== 'teams') return { error: 'kind must be drivers or teams', status: 400 };
      return { kind: 'standings', key: `standings:${kind}:${year}`, ttl: TTL.standings, params: { year, kind } };
    }

    // ---- provider passthrough: exactly what Blacktop publishes, nothing else ----------------------------
    case '/f1/events': {
      const year = search.get('year');
      if (!year || !YEAR.test(year)) return { error: 'year must be a four-digit year', status: 400 };
      return { kind: 'blacktopEvents', key: `events:${year}`, ttl: TTL.blacktopEvents, params: { year } };
    }

    case '/f1/drivers':
      return { kind: 'drivers', key: 'drivers', ttl: TTL.drivers };

    case '/f1/teams':
      return { kind: 'teams', key: 'teams', ttl: TTL.teams };

    case '/f1/standings/drivers':
      return { kind: 'standings', key: 'standings:drivers', ttl: TTL.standings, params: { kind: 'drivers' } };

    case '/f1/standings/teams':
      return { kind: 'standings', key: 'standings:teams', ttl: TTL.standings, params: { kind: 'teams' } };

    case '/f1/results': {
      const event = search.get('event');
      const session = search.get('session');
      if (!event || !session || !ID.test(event) || !ID.test(session)) {
        return { error: 'event and session must be identifiers', status: 400 };
      }
      return {
        kind: 'results',
        key: `results:${event}:${session}`,
        ttl: TTL.results,
        params: { event, session },
      };
    }

    default:
      return null;
  }
}

/**
 * Compares two strings without leaking their content through timing.
 * @param {string} a @param {string} b
 */
export async function sameToken(a, b) {
  const encoder = new TextEncoder();
  const left = encoder.encode(a ?? '');
  const right = encoder.encode(b ?? '');
  if (left.length !== right.length) {
    await crypto.subtle.digest('SHA-256', left);
    return false;
  }
  let diff = 0;
  for (let i = 0; i < left.length; i++) diff |= left[i] ^ right[i];
  return diff === 0;
}

/** The month bucket the quota counter uses, in UTC. */
export function monthKey(now) {
  return `quota:${now.getUTCFullYear()}-${String(now.getUTCMonth() + 1).padStart(2, '0')}`;
}

/**
 * The meeting that is running now, else the next one, else the most recent with a published schedule.
 * Pure, and the same rule as the app's `TimetableComposer.PickMeeting` — if one changes, both must.
 * @param {Array<{startsOn: string, endsOn: string, sessions: unknown[]}>} rounds
 * @param {string} today ISO date
 */
export function pickMeeting(rounds, today) {
  const schedulable = rounds.filter((round) => round.sessions?.length > 0);
  if (schedulable.length === 0) return null;
  const running = schedulable.find((round) => today >= round.startsOn && today <= round.endsOn);
  if (running) return running;
  const next = schedulable.find((round) => round.startsOn > today);
  return next ?? schedulable[schedulable.length - 1];
}

export const LIFETIMES = Object.freeze({ ...TTL });

/** Monthly ceiling; below 7 500 so a burst of hand-run requests cannot exhaust the plan. */
export const MONTHLY_LIMIT = 7000;
