import { cached } from '../../lib/cache.js';
import { errorResponse, json } from '../../lib/http.js';
import { loadAddresses, search } from '../../lib/addresses.js';

/** The address table changes rarely, so it is fetched from zoe.com.ua at most every 10 minutes. */
const FRESH_SECONDS = 600;

/**
 * GET /api/v1/addresses            → whole table for on-device autocomplete: rows of [street, house, queue, notOff]
 * GET /api/v1/addresses?q=Соборний 100 → up to 50 matches, same rules as the apps
 */
export default {
  async fetch(request: Request): Promise<Response> {
    try {
      const { data, fetchedAt, stale } = await cached('addresses:v1', FRESH_SECONDS, loadAddresses);
      const q = new URL(request.url).searchParams.get('q');
      const meta = { fetchedAt: new Date(fetchedAt).toISOString(), stale };
      return q === null
        ? json({ ...meta, columns: ['street', 'house', 'queue', 'notOff'], rows: data }, { cdnSeconds: 300 })
        : json({ ...meta, matches: search(data, q) }, { cdnSeconds: 300 });
    } catch (error) {
      return errorResponse(error);
    }
  },
};
