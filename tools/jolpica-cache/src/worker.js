import { DurableObject } from 'cloudflare:workers';
import { refreshSnapshots } from './index.js';
import { runGatedRefresh } from './refresh-gate.js';

export { default } from './index.js';

const clock = () => new Date();

export class RefreshGate extends DurableObject {
  run() {
    return runGatedRefresh(this.ctx,
      () => refreshSnapshots(this.env.JOLPICA_CACHE, fetch, clock(), undefined, clock), clock);
  }
}
