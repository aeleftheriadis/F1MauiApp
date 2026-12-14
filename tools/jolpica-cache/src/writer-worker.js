import { DurableObject } from 'cloudflare:workers';
import { handleWriterRequest, writerFetch } from './external-writer.js';

export default { fetch: writerFetch };

export class ExternalWriterGate extends DurableObject {
  fetch(request) {
    return handleWriterRequest(request, this.ctx, this.env.JOLPICA_CACHE);
  }
}
