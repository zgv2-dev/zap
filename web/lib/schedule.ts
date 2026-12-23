import { getText } from './http.js';
import { scheduleDates } from './dates.js';

/** OFF intervals as ["HH:mm", "HH:mm"]; everything else in the day is ON. "24:00" means midnight. */
export type Interval = [from: string, to: string];
/** queue ("1.1" … "6.2") → OFF intervals. */
export type QueueMap = Record<string, Interval[]>;

export interface Day {
  date: string; // yyyy-mm-dd, Kyiv
  source: 'zoe.com.ua' | 'svitlo.zp.ua';
  queues: QueueMap;
}

export interface ScheduleData {
  days: Day[];
  sources: { 'zoe.com.ua': boolean; 'svitlo.zp.ua': boolean };
}

const ZOE = 'https://www.zoe.com.ua/outage/';
const SHEET_ID = '1EbK2ssChtIBRxu1FXXOEFcUJEP0mpXYBRT7LiScBOFk';

/**
 * Both sources merged per day: the official posts on zoe.com.ua win (newest, include tomorrow as soon
 * as it is announced); the svitlo.zp.ua Google Sheet fills the days zoe has no post for.
 */
export async function loadSchedule(): Promise<ScheduleData> {
  const dates = scheduleDates();
  const [zoe, sheet] = await Promise.allSettled([
    getText(ZOE).then((html) => parseZoe(html, dates)),
    loadSheet(dates),
  ]);
  if (zoe.status === 'rejected' && sheet.status === 'rejected') {
    throw new AggregateError([zoe.reason, sheet.reason], 'Both schedule sources failed');
  }
  const z = zoe.status === 'fulfilled' ? zoe.value : new Map<string, QueueMap>();
  const s = sheet.status === 'fulfilled' ? sheet.value : new Map<string, QueueMap>();
  if (zoe.status === 'rejected') console.warn('zoe.com.ua:', zoe.reason);
  if (sheet.status === 'rejected') console.warn('svitlo.zp.ua sheet:', sheet.reason);

  const days = dates.flatMap((date): Day[] => {
    const fromZoe = z.get(date);
    if (fromZoe) return [{ date, source: 'zoe.com.ua', queues: fromZoe }];
    const fromSheet = s.get(date);
    return fromSheet ? [{ date, source: 'svitlo.zp.ua', queues: fromSheet }] : [];
  });
  return { days, sources: { 'zoe.com.ua': zoe.status === 'fulfilled', 'svitlo.zp.ua': sheet.status === 'fulfilled' } };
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

// ---- svitlo.zp.ua Google Sheet (gviz JSON) ---------------------------------------------------

interface SheetDay {
  date: string; // dd.MM.yyyy
  schedule?: { subqueue: string; intervals?: { start: string; end: string }[] }[];
}

const toDotted = (iso: string) => iso.split('-').reverse().join('.');
const fromDotted = (dotted: string) => dotted.split('.').reverse().join('-');

async function loadSheet(dates: string[]): Promise<Map<string, QueueMap>> {
  const where = dates.map((d) => `A='${toDotted(d)}'`).join(' or ');
  const url = new URL(`https://docs.google.com/spreadsheets/d/${SHEET_ID}/gviz/tq`);
  url.search = new URLSearchParams({ tqx: 'out:json', headers: '1', tq: `select F where ${where}` }).toString();
  return parseSheet(await getText(url.toString()));
}

export function parseSheet(body: string): Map<string, QueueMap> {
  // JSONP: /*O_o*/ google.visualization.Query.setResponse({...});
  const payload = JSON.parse(body.slice(body.indexOf('{'), body.lastIndexOf('}') + 1));
  const result = new Map<string, QueueMap>();
  for (const row of payload.table?.rows ?? []) {
    // The query selects only column F (raw JSON); still, take whichever cell holds the JSON.
    const raw = (row?.c ?? []).map((c: { v?: unknown } | null) => c?.v).find((v: unknown) => typeof v === 'string' && v.startsWith('{'));
    if (typeof raw !== 'string') continue;
    const day = JSON.parse(raw) as SheetDay;
    const queues: QueueMap = {};
    for (const q of day.schedule ?? []) {
      queues[q.subqueue] = (q.intervals ?? []).map(({ start, end }): Interval => [pad(start), pad(end)]);
    }
    result.set(fromDotted(day.date), queues);
  }
  return result;
}
