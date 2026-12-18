import assert from 'node:assert/strict';
import { test } from 'node:test';
import { verifyWorker } from './check-worker.mjs';

const key = 'A'.repeat(43);
const now = Date.parse('2026-12-13T17:10:00.000Z');
const url = 'https://f1app-jolpica-cache.f1mauiapp.workers.dev/v1/2026/calendar';
const snapshot = fetchedAt => Response.json({ fetchedAt });

function probe(anonymous, enrolled) {
  const responses = [anonymous, enrolled];
  const calls = [];
  return {
    calls,
    options: { clock: () => now, request(endpoint, options) {
      calls.push({ endpoint, authorization: options.headers.authorization, redirect: options.redirect });
      return responses.shift();
    } },
  };
}

test('requires private access and returns the fresh calendar timestamp', async () => {
  const fetchedAt = '2026-12-13T17:00:51.000Z';
  const { calls, options } = probe(new Response(null, { status: 401 }), snapshot(fetchedAt));
  assert.equal(await verifyWorker(key, options), fetchedAt);
  assert.deepEqual(calls, [
    { endpoint: url, authorization: undefined, redirect: 'error' },
    { endpoint: url, authorization: `Bearer ${key}`, redirect: 'error' },
  ]);
});

test('refuses to send a key when anonymous access is not rejected', async () => {
  const { calls, options } = probe(new Response(null, { status: 200 }));
  await assert.rejects(verifyWorker(key, options), /Anonymous calendar: expected HTTP 401, got 200/);
  assert.equal(calls.length, 1);
});

test('refuses a malformed key without making requests', async () => {
  const { calls, options } = probe();
  await assert.rejects(verifyWorker('', options), /JOLPICA_ALPHA_KEY is missing or invalid/);
  assert.equal(calls.length, 0);
});

test('treats a cache miss as a failed preflight', async () => {
  const { options } = probe(new Response(null, { status: 401 }), new Response(null, { status: 404 }));
  await assert.rejects(verifyWorker(key, options), /Enrolled calendar: expected HTTP 200, got 404/);
});

test('one-off acceptance allows the overnight snapshot within 12 hours', async () => {
  const fetchedAt = '2026-12-13T05:10:00.000Z';
  const { options } = probe(new Response(null, { status: 401 }), snapshot(fetchedAt));
  assert.equal(await verifyWorker(key, options), fetchedAt);
});

test('rejects missing, stale, and future timestamps', async () => {
  for (const fetchedAt of [undefined, '2026-12-13T05:09:59.999Z', '2026-12-13T17:10:00.001Z']) {
    const { options } = probe(new Response(null, { status: 401 }), snapshot(fetchedAt));
    await assert.rejects(verifyWorker(key, options), /Calendar snapshot timestamp is missing, invalid, or not fresh/);
  }
});

test('does not disclose a credential through a transport failure', async () => {
  await assert.rejects(verifyWorker(key, { clock: () => now, request() { throw new Error(key); } }), {
    message: 'Live Jolpica HTTPS request failed.',
  });
});
