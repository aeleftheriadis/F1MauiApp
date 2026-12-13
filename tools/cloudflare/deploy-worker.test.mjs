import assert from 'node:assert/strict';
import { test } from 'node:test';
import { deployWorker } from './deploy-worker.mjs';

const live = '11111111-2222-4333-8444-555555555555';
const candidate = 'aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee';
const kv = '1'.repeat(32);
const coordinator = '2'.repeat(32);

function fixture(worker = 'f1app-jolpica-cache') {
  const jolpica = worker === 'f1app-jolpica-cache';
  const name = jolpica ? 'JOLPICA_CACHE' : 'BLACKTOP_CACHE';
  const secrets = jolpica ? ['JOLPICA_ALPHA_KEY_DIGESTS'] : ['PROXY_TOKEN', 'BLACKTOP_KEY'];
  const bindings = [
    { type: 'kv_namespace', name, namespace_id: kv },
    ...secrets.map(name => ({ type: 'secret_text', name })),
    ...(jolpica ? [{ type: 'durable_object_namespace', name: 'JOLPICA_REFRESH', namespace_id: coordinator,
      class_name: 'RefreshGate' }] : []),
  ];
  const responses = {
    current: { versions: [{ version_id: live, percentage: 100 }] },
    active: { id: live, resources: { bindings } },
    upload: [{ type: 'version-upload', version: 1, worker_name: worker, version_id: candidate }],
    candidate: { id: candidate, resources: { bindings: structuredClone(bindings) } },
    promoted: { versions: [{ version_id: candidate, percentage: 100 }] },
  };
  const config = { name: worker, kv_namespaces: [{ binding: name, id: kv }] };
  const log = [];
  let promoted = false;
  const input = {
    worker, ref: 'refs/heads/master', accountId: '4'.repeat(32), apiToken: 'fixture-only',
    readConfig(target) {
      assert.equal(target.config, jolpica ? 'tools/jolpica-cache/wrangler.live.toml' : 'tools/blacktop-proxy/wrangler.toml');
      return config;
    },
    wrangler(_target, args) {
      log.push(args);
      assert.notEqual(args[0], 'triggers');
      assert.notEqual(args[0], 'deploy');
      assert.ok(!args.includes('--secrets-file'));
      switch (args.slice(0, 2).join(' ')) {
        case 'deployments status': return promoted ? responses.promoted : responses.current;
        case 'versions view': return args[2] === live ? responses.active : responses.candidate;
        case 'versions upload':
          assert.ok(args.includes('--keep-vars'));
          return responses.upload;
        case 'versions deploy':
          assert.ok(args.includes(`${candidate}@100%`));
          promoted = true;
          return null;
        default: assert.fail(`Unexpected operation ${args[0]}`);
      }
    },
    async smoke(url, expected) { log.push([url.pathname, expected]); },
  };
  return { input, config, responses, log };
}

const ran = (log, operation) => log.some(args => args[1] === operation);

for (const [label, change] of [
  ['wrong branch', ({ input }) => { input.ref = 'refs/heads/feature'; }],
  ['unknown Worker', ({ input }) => { input.worker = 'rehearsal'; }],
  ['missing credential', ({ input }) => { input.apiToken = ''; }],
  ['placeholder KV', ({ config }) => { config.kv_namespaces[0].id = '0'.repeat(32); }],
]) {
  test(`${label} stops before contacting Cloudflare`, async () => {
    const state = fixture();
    change(state);
    await assert.rejects(deployWorker(state.input));
    assert.deepEqual(state.log, []);
  });
}

for (const [label, change] of [
  ['mixed traffic', r => r.current.versions.push({ version_id: candidate, percentage: 20 })],
  ['active KV drift', r => { r.active.resources.bindings[0].namespace_id = coordinator; }],
  ['runtime secret stored as plain text', r => { r.active.resources.bindings[1].type = 'plain_text'; }],
]) {
  test(`${label} stops before uploading`, async () => {
    const { input, responses, log } = fixture();
    change(responses);
    await assert.rejects(deployWorker(input));
    assert.equal(ran(log, 'upload'), false);
  });
}

for (const [label, change] of [
  ['unrelated upload record', r => { r.upload[0].worker_name = 'other'; }],
  ['invalid upload version', r => { r.upload[0].version_id = 'invalid'; }],
  ['candidate KV drift', r => { r.candidate.resources.bindings[0].namespace_id = coordinator; }],
  ['missing candidate secret', r => { r.candidate.resources.bindings.splice(1, 1); }],
  ['candidate Durable Object drift', r => { r.candidate.resources.bindings[2].namespace_id = kv; }],
  ['changed active version during upload', r => { r.current.versions[0].version_id = candidate; }],
]) {
  test(`${label} stops before promoting`, async () => {
    const { input, responses, log } = fixture();
    if (label === 'changed active version during upload') {
      const wrangler = input.wrangler;
      input.wrangler = (target, args) => {
        const result = wrangler(target, args);
        if (args[1] === 'upload') change(responses);
        return result;
      };
    } else change(responses);
    await assert.rejects(deployWorker(input));
    assert.equal(ran(log, 'upload'), true);
    assert.equal(ran(log, 'deploy'), false);
  });
}

for (const worker of ['blacktop-proxy', 'f1app-jolpica-cache']) {
  test(`${worker} verifies 100% promotion and runs only its smoke checks`, async () => {
    const { input, log } = fixture(worker);
    assert.equal(await deployWorker(input), candidate);
    assert.ok(ran(log, 'deploy'));
    assert.deepEqual(log.slice(worker === 'blacktop-proxy' ? -2 : -1), worker === 'blacktop-proxy'
      ? [['/health', 200], ['/v1/weekend', 401]]
      : [[`/v1/${new Date().getUTCFullYear()}/calendar`, 401]]);
  });
}

test('wrong promoted version fails before smoke', async () => {
  const { input, responses, log } = fixture();
  responses.promoted = responses.current;
  await assert.rejects(deployWorker(input), /100%/);
  assert.equal(ran(log, 'deploy'), true);
  assert.equal(log.some(([command]) => command.startsWith('/')), false);
});

test('a failed live smoke does not roll back or retry promotion', async () => {
  const { input, log } = fixture();
  input.smoke = async () => { throw Error('Expected HTTP 401; received 200'); };
  await assert.rejects(deployWorker(input), /Expected HTTP 401/);
  assert.equal(log.filter(([, operation]) => operation === 'deploy').length, 1);
});
