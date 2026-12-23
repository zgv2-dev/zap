import { getText } from './http.js';
import { scheduleDates } from './dates.js';

/** OFF intervals as ["HH:mm", "HH:mm"]; everything else in the day is ON. "24:00" means midnight. */
export type Interval = [from: string, to: string];
/** queue ("1.1" … "6.2") → OFF intervals. */
export type QueueMap = Record<string, Interval[]>;

export interface Day {
  date: string; // yyyy-mm-dd, Kyiv
  queues: QueueMap;
}

export interface ScheduleData {
  days: Day[];
}

const ZOE = 'https://www.zoe.com.ua/outage/';

/** The official schedule posts on zoe.com.ua, the one source of truth (other sites only mirror it). */
export async function loadSchedule(): Promise<ScheduleData> {
  const dates = scheduleDates();
  const html = await getText(ZOE);
  // No posts at all means the page changed or broke; keep serving the last good copy instead.
  if (!html.includes('<article')) throw new Error('zoe.com.ua: no posts on the outage page');
  const byDate = parseZoe(html, dates);
  return { days: dates.flatMap((date) => (byDate.has(date) ? [{ date, queues: byDate.get(date)! }] : [])) };
}

// ---- zoe.com.ua posts ----------------------------------------------------------------------

const MONTHS = ['СІЧНЯ', 'ЛЮТОГО', 'БЕРЕЗНЯ', 'КВІТНЯ', 'ТРАВНЯ', 'ЧЕРВНЯ', 'ЛИПНЯ', 'СЕРПНЯ', 'ВЕРЕСНЯ', 'ЖОВТНЯ', 'ЛИСТОПАДА', 'ГРУДНЯ'];
const articleRe = /<article[^>]*>.*?<h2[^>]*>(.*?)<\/h2>(.*?)<\/article>/gs;
const titleDateRe = new RegExp(`(\\d{1,2})\\s+(${MONTHS.join('|')})`);
const lineRe = /^\s*(\d\.\d)\s*:\s*(.*)$/gm;
const intervalRe = /(\d{1,2}:\d{2})\s*[–—-]\s*(\d{1,2}:\d{2})/g;
const stripTags = (s: string) => s.replace(/<[^>]+>/g, '');

/**
 * Articles are newest first and a day can have several "ОНОВЛЕНО ГПВ НА 9 ЛИСТОПАДА" updates,
 * so the first article for a date wins.
 */
export function parseZoe(html: string, dates: string[]): Map<string, QueueMap> {
  const result = new Map<string, QueueMap>();
  for (const [, rawTitle, rawBody] of html.matchAll(articleRe)) {
    const m = titleDateRe.exec(stripTags(rawTitle).toUpperCase());
    if (!m) continue;
    const day = Number(m[1]);
    const month = MONTHS.indexOf(m[2]) + 1;
    const date = dates.find((d) => Number(d.slice(8, 10)) === day && Number(d.slice(5, 7)) === month);
    if (!date || result.has(date)) continue;
    const text = stripTags(rawBody.replace(/<br\s*\/?>/g, '\n'))
      .replaceAll('&#8211;', '–')
      .replaceAll('&nbsp;', ' ')
      .replaceAll('\u00a0', ' ');
    const queues: QueueMap = {};
    for (const [, queue, rest] of text.matchAll(lineRe)) {
      queues[queue] = [...rest.matchAll(intervalRe)].map(([, from, to]): Interval => [pad(from), pad(to)]);
    }
    if (Object.keys(queues).length > 0) result.set(date, queues);
  }
  return result;
}

const pad = (hhmm: string) => hhmm.trim().padStart(5, '0');
