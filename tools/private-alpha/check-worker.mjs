// One-off acceptance branch only: use the already verified overnight publication.
const maxSnapshotAgeMs = 12 * 60 * 60_000;

export async function verifyWorker(key, { request = fetch, clock = Date.now } = {}) {
  if (typeof key !== 'string' || key.length !== 43 || !/^[A-Za-z0-9_-]+$/.test(key)) {
    throw new Error('JOLPICA_ALPHA_KEY is missing or invalid.');
  }
  const year = new Date(clock()).getUTCFullYear();
  const url = `https://f1app-jolpica-cache.f1mauiapp.workers.dev/v1/${year}/calendar`;
  async function get(headers) {
    try {
      return await request(url, { headers, redirect: 'error', signal: AbortSignal.timeout(8_000) });
    } catch {
      throw new Error('Live Jolpica HTTPS request failed.');
    }
  }

  const anonymous = await get({});
  await anonymous.body?.cancel().catch(() => {});
  if (anonymous.status !== 401) {
    throw new Error(`Anonymous calendar: expected HTTP 401, got ${anonymous.status}.`);
  }
  const enrolled = await get({ authorization: `Bearer ${key}` });
  if (enrolled.status !== 200) {
    await enrolled.body?.cancel().catch(() => {});
    throw new Error(`Enrolled calendar: expected HTTP 200, got ${enrolled.status}.`);
  }
  const snapshot = await enrolled.json().catch(() => null);
  const fetchedAt = typeof snapshot?.fetchedAt === 'string' ? Date.parse(snapshot.fetchedAt) : NaN;
  const age = clock() - fetchedAt;
  if (!Number.isFinite(age) || age < 0 || age > maxSnapshotAgeMs) {
    throw new Error('Calendar snapshot timestamp is missing, invalid, or not fresh.');
  }
  return new Date(fetchedAt).toISOString();
}

if (import.meta.main) {
  try {
    const fetchedAt = await verifyWorker(process.env.JOLPICA_ALPHA_KEY);
    console.log(`Jolpica Worker verified: anonymous 401, enrolled 200, calendar fetched at ${fetchedAt}.`);
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
