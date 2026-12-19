import { pathToFileURL } from 'node:url';
import { refreshSnapshots } from './index.js';

export async function collectSnapshots(writerOrigin, key, { fetchWriter = fetch, fetchUpstream = fetch, wait } = {}) {
  const post = (path, body) => fetchWriter(`${writerOrigin}/${path}`, {
    method: 'POST', redirect: 'error', signal: AbortSignal.timeout(45_000),
    headers: { Authorization: `Bearer ${key}`, 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const response = await post('claim');
  if (response.status === 409) return 'blocked';
  if (response.status !== 200) throw new Error('Writer did not grant a claim');
  const { claim, asOf } = await response.json();
  const now = new Date(asOf);
  if (!Number.isFinite(+now) || typeof claim !== 'string' || !/^[0-9a-f-]{36}$/.test(claim)) throw new Error('Malformed writer claim');
  const snapshots = { calendar: null, standings: null, classifications: {} };
  const sink = {
    async get() { return null; },
    async put(key, value) {
      const [, route] = key.split('/');
      const { bodies } = JSON.parse(value);
      if (route === 'calendar' || route === 'standings') snapshots[route] = bodies;
      else snapshots.classifications[route] = bodies;
    },
  };
  let retryAfter = null;
  const notBefore = await refreshSnapshots(sink, async (url, options) => {
    const upstream = await fetchUpstream(url, options);
    if (upstream.status === 429) retryAfter = upstream.headers.get('Retry-After');
    return upstream;
  }, now, wait);
  const complete = Boolean(snapshots.calendar && snapshots.standings);
  const payload = { claim, snapshots: complete ? snapshots : null };
  if (notBefore && retryAfter === null) {
    retryAfter = String(Math.max(1, Math.ceil((notBefore - +now) / 1000)));
  }
  const result = await post('settle', notBefore ? { claim, retryAfter } : payload);
  if (result.status !== 204) throw new Error('Writer did not accept settlement');
  if (notBefore) return 'throttled';
  return complete ? 'published' : 'incomplete';
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    const { JOLPICA_WRITER_ORIGIN: origin, JOLPICA_WRITER_KEY: key } = process.env;
    if (!/^https:\/\/f1app-jolpica-writer\.[a-z0-9-]+\.workers\.dev$/.test(origin ?? '')
        || !/^[A-Za-z0-9_-]{43}$/.test(key ?? '')) throw new Error('Missing or invalid writer configuration');
    const outcome = await collectSnapshots(origin, key);
    console.log(`Jolpica snapshot collector: ${outcome}`);
    if (outcome !== 'published') process.exitCode = 1;
  } catch {
    console.error('Jolpica collector failed; verify writer state before running again');
    process.exitCode = 1;
  }
}
