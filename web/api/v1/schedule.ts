import { cached } from '../../lib/cache.js';
import { errorResponse, json } from '../../lib/http.js';
import { loadSchedule } from '../../lib/schedule.js';

/**
 * GET /api/v1/schedule[?queue=3.1]
 * Yesterday, today and tomorrow (Kyiv) as OFF intervals per queue. Fetched from zoe.com.ua
 * at most once a minute; everyone else gets the cached copy.
 */
export default {
  async fetch(request: Request): Promise<Response> {
    try {
      const { data, fetchedAt, stale } = await cached('schedule:v2', 60, loadSchedule);
      const queue = new URL(request.url).searchParams.get('queue');
      const days = queue
        ? data.days.map(({ date, queues }) => ({ date, queues: { [queue]: queues[queue] ?? [] } }))
        : data.days;
      return json({ fetchedAt: new Date(fetchedAt).toISOString(), stale, days });
    } catch (error) {
      return errorResponse(error);
    }
  },
};
