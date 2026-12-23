import { getText } from './http.js';

/** [street, house, queue, hours-not-switched-off]. Blank queue = never switched off by the hourly schedule. */
export type Row = [street: string, house: string, queue: string, notOff: string];

/** zoe.com.ua's "Дізнатися свою чергу" Apps Script: one call returns the whole table (~13k rows). */
const SCRIPT =
  'https://script.google.com/macros/s/AKfycbwFgBo9W8JL_7FqghJ1hDiE-Fyxzs4GZJAq2xhTseOiv5ZnkusMKj0_g9R0DJKko19r/callback?nocache_id=1';

/** Replicates google.script.run.getData(); the response is `)]}'` + [["op.exec",[0,"(json string)"]],...]. */
export async function loadAddresses(): Promise<Row[]> {
  const body = await getText(SCRIPT, {
    method: 'POST',
    headers: { 'X-Same-Domain': '1', 'Content-Type': 'application/x-www-form-urlencoded;charset=utf-8' },
    body: new URLSearchParams({ request: '["getData","[]",null,[0],null,null,1,0]' }),
  });
  return parseAddresses(body);
}

export function parseAddresses(body: string): Row[] {
  const outer = JSON.parse(body.slice(body.indexOf('\n') + 1));
  const table = JSON.parse(outer[0][1][1]) as unknown[][];
  return table.map((r) => [0, 1, 2, 3].map((i) => String(r[i] ?? '').trim()) as Row).filter(([street]) => street);
}

export interface Match {
  street: string;
  house: string;
  /** Empty when the address is not switched off by the hourly schedule. */
  queue: string;
  notOff: string;
}

const PREFIXES = new Set(['вул', 'вулиця', 'пр', 'пр-т', 'пр-кт', 'просп', 'проспект', 'бул', 'бульвар', 'пров', 'провулок', 'пл', 'площа', 'ш', 'шосе']);

export const norm = (s: string) =>
  s.toLowerCase().replace(/[ʼ’'`"]/g, '').replace(/[–—]/g, '-').replaceAll('.', ' ');

/** Same rules as the apps: the last token starting with a digit is the house, the rest the street. */
export function search(rows: Row[], query: string, limit = 50): Match[] {
  const tokens = norm(query).split(/[\s,]+/).filter(Boolean);
  const houseIdx = tokens.findLastIndex((t) => /^\d/.test(t));
  const house = houseIdx >= 0 ? tokens[houseIdx] : undefined;
  const streetWords = tokens.filter((t, i) => i !== houseIdx && t.length > 1 && !PREFIXES.has(t));
  if (streetWords.length === 0) return [];

  const onStreet = rows.filter(([street]) => {
    const s = norm(street);
    return streetWords.every((w) => s.includes(w));
  });
  const hits = house ? onStreet.filter(([, h]) => houseMatches(h, house)) : onStreet;
  const seen = new Set<string>();
  return hits
    .map(([street, h, queue, notOff]) => ({ street, house: h, queue, notOff }))
    .filter((m) => !seen.has(`${m.street}|${m.house}`) && seen.add(`${m.street}|${m.house}`))
    .slice(0, limit);
}

/** House fields look like "1|3|6Б", "7-13", "10 п.1–2", "24/Соборний 68". */
function houseMatches(field: string, house: string): boolean {
  const h = house.toLowerCase();
  const hNum = /^\d+$/.test(h) ? Number(h) : undefined;
  return norm(field).split(/[|,;]/).some((part) => {
    const head = part.trim().split(' ')[0].split('/')[0];
    if (head === h) return true;
    const range = /^(\d+)-(\d+)$/.exec(head);
    return !!range && hNum !== undefined && hNum >= Number(range[1]) && hNum <= Number(range[2]);
  });
}
