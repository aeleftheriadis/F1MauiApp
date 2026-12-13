export const origin = 'https://api.jolpi.ca/ergast/f1/';
export const license = 'https://creativecommons.org/licenses/by-nc-sa/4.0/';
export const maxAgeSeconds = 72 * 3600;
export const maxBodyBytes = 256 * 1024;
export const userAgent = 'F1MauiApp/0.1 (https://github.com/aeleftheriadis/F1MauiApp)';

const roundNumber = /^(?:[1-9]|[12][0-9]|30)$/;
const text = (value) => typeof value === 'string' && value.trim().length > 0;
const position = (value) => typeof value === 'string' && /^[1-9][0-9]*$/.test(value);
const number = (value) => text(value) && Number.isFinite(Number(value));
const date = /^[0-9]{4}-[0-9]{2}-[0-9]{2}$/;
const time = /^[0-9]{2}:[0-9]{2}:[0-9]{2}Z$/;

export function routeKey(url, season) {
  const match = /^\/v1\/([0-9]{4})\/(?:(calendar|standings)|([0-9]+)\/classification)$/.exec(url.pathname);
  if (!match || url.search || match[1] !== season || (match[3] && !roundNumber.test(match[3]))) return null;
  return `${season}/${match[2] ?? `${match[3]}/classification`}`;
}

function raceStart(race) {
  if (!date.test(race.date) || (race.time != null && !time.test(race.time))) return NaN;
  const day = Date.parse(`${race.date}T00:00:00Z`);
  if (!Number.isFinite(day) || new Date(day).toISOString().slice(0, 10) !== race.date) return NaN;
  // Jolpica sometimes omits time; wait through the whole published calendar day in that case.
  return Date.parse(`${race.date}T${race.time ?? '23:59:59Z'}`);
}

const usableRace = (race, season) => race?.season === season && roundNumber.test(race.round)
  && text(race.Circuit?.circuitId) && text(race.raceName) && Number.isFinite(raceStart(race));
const usableTable = (rows, max) => Array.isArray(rows) && rows.length > 0 && rows.length <= max;

export function calendarRounds(data, season, now) {
  const table = data?.RaceTable;
  const races = table?.Races;
  if (table?.season !== season || !usableTable(races, 30) || data.total !== String(races.length)
      || !races.every((race) => usableRace(race, season))
      || new Set(races.map((race) => race.round)).size !== races.length) return null;

  return races
    .map((race) => ({ round: Number(race.round), start: raceStart(race) }))
    .filter(({ start }) => start <= +now - 4 * 3600_000)
    .sort((a, b) => b.start - a.start || b.round - a.round)
    .slice(0, 3)
    .map(({ round }) => round);
}

export function standingsRound(data, season, kind) {
  const lists = data?.StandingsTable?.StandingsLists;
  const list = lists?.[0];
  const rows = list?.[kind];
  if (!Array.isArray(lists) || lists.length !== 1 || list?.season !== season
      || !roundNumber.test(list.round) || !usableTable(rows, 100) || data.total !== String(rows.length)) return null;
  const valid = rows.every((row) => position(row?.position) && number(row.points) && number(row.wins)
    && (kind === 'DriverStandings' ? text(row.Driver?.driverId) : text(row.Constructor?.constructorId)));
  return valid ? list.round : null;
}

export function isClassification(data, season, round) {
  const races = data?.RaceTable?.Races;
  const race = races?.[0];
  const rows = race?.Results;
  return Array.isArray(races) && races.length === 1 && usableRace(race, season) && race.round === String(round)
    && usableTable(rows, 30) && data.total === String(rows.length)
    && rows.every((row) => position(row?.position) && text(row.Driver?.driverId) && text(row.Constructor?.constructorId));
}

function parseHttpDate(value, now) {
  const asctime = /^([A-Z][a-z]{2}) ([A-Z][a-z]{2}) ( [1-9]|[0-9]{2}) (\d{2}:\d{2}:\d{2}) (\d{4})$/.exec(value);
  const rfc850 = /^(Sunday|Monday|Tuesday|Wednesday|Thursday|Friday|Saturday), (\d{2})-([A-Z][a-z]{2})-(\d{2}) (\d{2}:\d{2}:\d{2}) GMT$/.exec(value);
  if (asctime) {
    const [, weekday, month, day, time, year] = asctime;
    value = `${weekday}, ${day.replace(' ', '0')} ${month} ${year} ${time} GMT`;
  } else if (rfc850) {
    const [, weekday, day, month, shortYear, time] = rfc850;
    // RFC 9110 resolves obsolete two-digit years against a rolling 50-year horizon.
    const horizon = new Date(now);
    horizon.setUTCFullYear(now.getUTCFullYear() + 50);
    const year = Math.floor(horizon.getUTCFullYear() / 100) * 100 + Number(shortYear);
    const format = (y) => `${weekday.slice(0, 3)}, ${day} ${month} ${y} ${time} GMT`;
    value = Date.parse(format(year)) > +horizon ? format(year - 100) : format(year);
  }
  const timestamp = new Date(value);
  return Number.isFinite(+timestamp) && timestamp.toUTCString() === value ? +timestamp : NaN;
}

export function cooldownUntil(value, now) {
  const time = typeof value !== 'string' ? NaN
    : /^[0-9]+$/.test(value) ? +now + Number(value) * 1000 : parseHttpDate(value, now);
  const valid = Number.isFinite(time) && time <= 8.64e15;
  return valid ? Math.max(time, +now + 60_000) : +now + 3600_000;
}
