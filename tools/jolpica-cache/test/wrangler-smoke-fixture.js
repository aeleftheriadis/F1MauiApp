// Local Wrangler entry only: the production handlers and DO never get a network fetch.
import worker from '../src/worker.js';
import { origin } from '../src/policy.js';

export { RefreshGate } from '../src/worker.js';

globalThis.fetch = async (url) => {
  const season = String(new Date().getUTCFullYear());
  if (url !== `${origin}${season}.json?limit=30`) return new Response(null, { status: 503 });
  return Response.json({ MRData: { total: '1', RaceTable: { season, Races: [{
    season, round: '1', raceName: 'Wrangler smoke fixture', date: `${season}-12-31`, time: '23:59:59Z',
    Circuit: { circuitId: 'fixture' },
  }] } } });
};

export default {
  fetch(request, env) {
    return worker.fetch(request, { JOLPICA_CACHE: env.JOLPICA_CACHE });
  },
  scheduled(controller, env, ctx) {
    return worker.scheduled(controller, { JOLPICA_REFRESH: {
      getByName(name) {
        if (name !== 'jolpica-refresh') throw new Error('Unexpected refresh gate name');
        return env.JOLPICA_REFRESH.getByName(name);
      },
    } }, ctx);
  },
};
