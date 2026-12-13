import { execFileSync } from 'node:child_process';
import { mkdtempSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const targets = {
  'blacktop-proxy': {
    config: 'tools/blacktop-proxy/wrangler.toml',
    directory: 'tools/blacktop-proxy',
    kv: 'BLACKTOP_CACHE',
    secrets: ['BLACKTOP_KEY', 'PROXY_TOKEN'],
  },
  'f1app-jolpica-cache': {
    config: 'tools/jolpica-cache/wrangler.live.toml',
    directory: 'tools/jolpica-cache',
    kv: 'JOLPICA_CACHE',
    secrets: ['JOLPICA_ALPHA_KEY_DIGESTS'],
    durableObject: 'JOLPICA_REFRESH',
  },
};
const namespaceId = /^(?!0{32}$)[a-f0-9]{32}$/;
const versionId = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/;

function checkBindings(version, id, target, kv, coordinator) {
  const bindings = version?.resources?.bindings;
  if (version?.id !== id || !Array.isArray(bindings)) throw Error('Unexpected Worker version metadata');
  const binding = name => {
    const matches = bindings.filter(b => b.name === name);
    if (matches.length !== 1) throw Error(`Missing or duplicate binding: ${name}`);
    return matches[0];
  };
  const cache = binding(target.kv);
  if (cache.type !== 'kv_namespace' || cache.namespace_id !== kv) throw Error(`KV binding drift: ${target.kv}`);
  for (const name of target.secrets) {
    if (binding(name).type !== 'secret_text') throw Error(`Expected a secret binding: ${name}`);
  }
  if (!target.durableObject) return;
  const durable = binding(target.durableObject);
  if (durable.type !== 'durable_object_namespace' || durable.class_name !== 'RefreshGate'
      || !namespaceId.test(durable.namespace_id) || (coordinator && durable.namespace_id !== coordinator)) {
    throw Error(`Durable Object binding drift: ${target.durableObject}`);
  }
  return durable.namespace_id;
}

export async function deployWorker({ worker, ref, accountId, apiToken, readConfig, wrangler, smoke }) {
  if (ref !== 'refs/heads/master') throw Error('Worker deployment requires refs/heads/master');
  if (!Object.hasOwn(targets, worker)) throw Error('Unknown production Worker');
  if (!namespaceId.test(accountId) || !apiToken?.trim()) throw Error('Missing or invalid Cloudflare deploy credentials');

  const target = targets[worker];
  const config = readConfig(target);
  const [cache] = config.kv_namespaces ?? [];
  if (config.name !== worker || config.kv_namespaces?.length !== 1 || cache?.binding !== target.kv
      || !namespaceId.test(cache.id)) throw Error(`Invalid production config for ${worker}`);

  const run = (...args) => wrangler(target, [...args, '--name', worker]);
  const current = () => {
    const { versions } = run('deployments', 'status', '--json');
    if (versions?.length !== 1 || versions[0].percentage !== 100 || !versionId.test(versions[0].version_id)) {
      throw Error('Expected exactly one active Worker version at 100%');
    }
    return versions[0].version_id;
  };
  const view = id => run('versions', 'view', id, '--json');
  const active = current();
  const coordinator = checkBindings(view(active), active, target, cache.id);
  const records = run('versions', 'upload', '--keep-vars').filter(r => r.type === 'version-upload');
  const [upload] = records;
  if (records.length !== 1 || upload.version !== 1 || upload.worker_name !== worker
      || !versionId.test(upload.version_id) || upload.version_id === active) throw Error('Unexpected version-upload record');

  const id = upload.version_id;
  checkBindings(view(id), id, target, cache.id, coordinator);
  if (current() !== active) throw Error('Active version changed during upload; candidate not promoted');
  run('versions', 'deploy', `${id}@100%`, '--yes');
  if (current() !== id) throw Error('Uploaded Worker version did not reach 100%');

  const year = new Date().getUTCFullYear();
  const origin = `https://${worker}.f1mauiapp.workers.dev`;
  if (worker === 'blacktop-proxy') {
    await smoke(new URL('/health', origin), 200);
    await smoke(new URL(`/v1/weekend?year=${year}`, origin), 401);
  } else {
    await smoke(new URL(`/v1/${year}/calendar`, origin), 401);
  }
  return id;
}

const root = fileURLToPath(new URL('../..', import.meta.url));
const require = createRequire(import.meta.url);
const cli = {
  readConfig({ directory, config }) {
    const { unstable_readConfig } = require(join(root, directory, 'node_modules/wrangler'));
    return unstable_readConfig({ config: join(root, config) });
  },
  wrangler({ directory, config }, args) {
    const upload = args[0] === 'versions' && args[1] === 'upload';
    const output = upload ? join(mkdtempSync(join(tmpdir(), 'worker-version-')), 'upload.jsonl') : null;
    const bin = join(root, directory, 'node_modules/wrangler/bin/wrangler.js');
    const env = { ...process.env, WRANGLER_SEND_METRICS: 'false' };
    if (output) env.WRANGLER_OUTPUT_FILE_PATH = output;
    try {
      const text = execFileSync(process.execPath, [bin, ...args, '--config', join(root, config)], {
        cwd: root, env, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], timeout: 120_000,
      });
      if (output) return readFileSync(output, 'utf8').trim().split(/\r?\n/).map(line => JSON.parse(line));
      if (args.includes('--json')) return JSON.parse(text);
    } catch (error) {
      throw Error(`Wrangler ${args[0]} ${args[1]} failed${error.status == null ? '' : ` (exit ${error.status})`}`);
    }
  },
  async smoke(url, expected) {
    const response = await fetch(url, { redirect: 'manual', signal: AbortSignal.timeout(10_000) });
    await response.body?.cancel();
    if (response.status !== expected) {
      throw Error(`${url.pathname}: expected HTTP ${expected}, received ${response.status}`);
    }
  },
};

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const version = await deployWorker({
      worker: process.argv[2], ref: process.env.GITHUB_REF, accountId: process.env.CLOUDFLARE_ACCOUNT_ID,
      apiToken: process.env.CLOUDFLARE_API_TOKEN, ...cli,
    });
    console.log(`Verified ${process.argv[2]} at 100% on version ${version}`);
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
