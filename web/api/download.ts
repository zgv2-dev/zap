import { getText } from '../lib/http.js';

/** GET /download/android → the newest APK, as listed in the update manifest (zeus.json; svitlograph.json and latest.json belong to the earlier app IDs). */
export default {
  async fetch(request: Request): Promise<Response> {
    const { apk } = JSON.parse(await getText(new URL('/api/android/zeus.json', request.url).toString())) as { apk: string };
    return new Response(null, {
      status: 302,
      headers: { Location: `/api/android/${encodeURIComponent(apk)}`, 'Cache-Control': 'no-store' },
    });
  },
};
