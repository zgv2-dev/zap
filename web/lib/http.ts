const UA = 'Mozilla/5.0 (compatible; Svitlograph/1.0; +https://svitlograph.zgv2.dev)';

export async function getText(url: string, init: RequestInit = {}): Promise<string> {
  const res = await fetch(url, {
    ...init,
    headers: { 'User-Agent': UA, ...init.headers },
    signal: AbortSignal.timeout(20_000),
  });
  if (!res.ok) throw new Error(`${new URL(url).host}: HTTP ${res.status}`);
  return res.text();
}

/** JSON response for the apps and the website: CDN keeps it [cdnSeconds], phones always ask again. */
export function json(body: unknown, { status = 200, cdnSeconds = 30 } = {}): Response {
  return Response.json(body, {
    status,
    headers: {
      'Cache-Control': 'public, max-age=0, must-revalidate',
      'CDN-Cache-Control': status === 200 ? `public, s-maxage=${cdnSeconds}` : 'no-store',
      'Access-Control-Allow-Origin': '*',
    },
  });
}

export function errorResponse(error: unknown): Response {
  console.error(error);
  return json({ error: 'Джерела графіків зараз недоступні. Спробуйте за хвилину.' }, { status: 502 });
}
