import { getText } from '../lib/http.js';

/** GET /download/android → the newest APK, as listed in the update manifest (svitlograph.json; latest.json stays on the old-ID 1.1.14 bridge). */
export default {
  async fetch(request: Request): Promise<Response> {
    const { apk } = JSON.parse(await getText(new URL('/api/android/svitlograph.json', request.url).toString())) as { apk: string };
    return new Response(null, {
      status: 302,
      headers: { Location: `/api/android/${encodeURIComponent(apk)}`, 'Cache-Control': 'no-store' },
    });
  },
};
