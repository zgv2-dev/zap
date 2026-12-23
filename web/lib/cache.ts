import { getCache } from '@vercel/functions';

export interface Cached<T> {
  data: T;
  /** When the data was fetched from the source sites (epoch ms). */
  fetchedAt: number;
  /** True when the sources failed and an older copy was served instead. */
  stale: boolean;
}

/** Entries outlive their freshness so an older copy can be served when the sources are down. */
const KEEP_SECONDS = 2 * 24 * 3600;

/**
 * Reads [key] from Vercel's Runtime Cache. Once it is older than [freshSeconds], it is fetched again
 * from the source with [load]; if that fails, the older copy is returned with `stale: true`.
 */
export async function cached<T>(key: string, freshSeconds: number, load: () => Promise<T>): Promise<Cached<T>> {
  const cache = getCache();
  const hit = (await cache.get(key).catch(() => null)) as Omit<Cached<T>, 'stale'> | null;
  if (hit && Date.now() - hit.fetchedAt < freshSeconds * 1000) return { ...hit, stale: false };
  try {
    const entry = { data: await load(), fetchedAt: Date.now() };
    await cache.set(key, entry, { ttl: KEEP_SECONDS, name: key }).catch(() => {});
    return { ...entry, stale: false };
  } catch (error) {
    if (hit) return { ...hit, stale: true };
    throw error;
  }
}
