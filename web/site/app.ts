// Website script: Android download link, address search and the live schedule for a queue.

type Interval = [from: string, to: string];
interface Day { date: string; queues: Record<string, Interval[]> }
interface ScheduleResponse { fetchedAt: string; stale: boolean; days: Day[] }
interface Match { street: string; house: string; queue: string; notOff: string }

const QUEUES = [1, 2, 3, 4, 5, 6].flatMap((n) => [`${n}.1`, `${n}.2`]);
const $ = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;
const el = <K extends keyof HTMLElementTagNameMap>(tag: K, props: Partial<HTMLElementTagNameMap[K]> = {}, ...children: (Node | string)[]) => {
  const node = Object.assign(document.createElement(tag), props);
  node.append(...children);
  return node;
};

// ---- Android download ---------------------------------------------------------------------

fetch('/api/android/latest.json', { cache: 'no-store' })
  .then((r) => r.json())
  .then(({ versionName, apk }: { versionName: string; apk: string }) => {
    $<HTMLAnchorElement>('android').href = `/api/android/${encodeURIComponent(apk)}`;
    $('android-version').textContent = `Версія ${versionName}. `;
  })
  .catch(() => {});

// ---- Kyiv time helpers --------------------------------------------------------------------

const kyivParts = (d = new Date()) => {
  const p = Object.fromEntries(
    new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Kyiv', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })
      .formatToParts(d).map(({ type, value }) => [type, value]),
  );
  return { date: `${p.year}-${p.month}-${p.day}`, minutes: Number(p.hour) * 60 + Number(p.minute) };
};
const toMin = (hhmm: string) => { const [h, m] = hhmm.split(':').map(Number); return h * 60 + m; };
const dayName = (iso: string, today: string) => {
  const diff = (Date.parse(iso) - Date.parse(today)) / 864e5;
  const label = new Date(`${iso}T12:00:00Z`).toLocaleDateString('uk-UA', { day: 'numeric', month: 'long', timeZone: 'UTC' });
  return [diff === 0 ? 'Сьогодні' : diff === 1 ? 'Завтра' : diff === -1 ? 'Вчора' : label, label] as const;
};

/** 48 half-hour slots, true = OFF. */
const slots = (off: Interval[]) => {
  const s = Array<boolean>(48).fill(false);
  for (const [from, to] of off) {
    const a = Math.floor(toMin(from) / 30);
    const b = toMin(to) <= toMin(from) ? 48 : Math.ceil(toMin(to) / 30);
    for (let i = a; i < Math.min(b, 48); i++) s[i] = true;
  }
  return s;
};

// ---- 24-hour ring ------------------------------------------------------------------------

const SVG = 'http://www.w3.org/2000/svg';
const svg = <K extends keyof SVGElementTagNameMap>(tag: K, attrs: Record<string, string | number>, text?: string) => {
  const node = document.createElementNS(SVG, tag);
  for (const [k, v] of Object.entries(attrs)) node.setAttribute(k, String(v));
  if (text) node.textContent = text;
  return node;
};
const polar = (minutes: number, r: number) => {
  const a = (minutes / 1440) * 2 * Math.PI;
  return [200 + r * Math.sin(a), 200 - r * Math.cos(a)] as const;
};
const arc = (from: number, to: number, r: number) => {
  const [x0, y0] = polar(from, r);
  const [x1, y1] = polar(to, r);
  return `M${x0.toFixed(1)} ${y0.toFixed(1)} A${r} ${r} 0 ${to - from > 720 ? 1 : 0} 1 ${x1.toFixed(1)} ${y1.toFixed(1)}`;
};
const hhmm = (slot: number) => `${String(Math.floor(slot / 2)).padStart(2, '0')}:${slot % 2 ? '30' : '00'}`;

/** Runs of equal half-hour slots: [startSlot, endSlot, off]. */
const runs = (s: boolean[]) => {
  const out: [number, number, boolean][] = [];
  s.forEach((off, i) => (out.at(-1)?.[2] === off ? (out.at(-1)![1] = i + 1) : out.push([i, i + 1, off])));
  return out;
};

/** Draws today on the ring; `s` is undefined when no queue is chosen yet. */
function drawRing(minutes: number, dateLabel: string, s?: boolean[], status?: { off: boolean; until: string }) {
  const ring = $('ring') as unknown as SVGSVGElement;
  const nodes: SVGElement[] = [];
  const gap = 6; // minutes of gap between runs
  const parts = s ? runs(s) : [];
  if (parts.length > 1) {
    for (const [a, b, off] of parts) nodes.push(svg('path', { d: arc(a * 30 + gap, b * 30 - gap, 160), class: `arc ${off ? 'off' : 'on'}` }));
  } else {
    const state = parts.length ? (parts[0][2] ? 'off' : 'on') : 'track';
    nodes.push(svg('circle', { cx: 200, cy: 200, r: 160, class: `arc ${state}` }));
  }
  for (let h = 0; h < 24; h += 3) {
    const [x, y] = polar(h * 60, 126);
    nodes.push(svg('text', { x: x.toFixed(1), y: (y + 5).toFixed(1), class: 'h' }, String(h).padStart(2, '0')));
  }
  const [x1, y1] = polar(minutes, 136);
  const [x2, y2] = polar(minutes, 190);
  nodes.push(svg('line', { x1, y1, x2, y2, class: 'hand' }));
  const time = `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
  nodes.push(svg('text', { x: 200, y: status ? 196 : 206, class: 'c1' }, time));
  if (status) {
    nodes.push(svg('text', { x: 200, y: 228, class: `c2${status.off ? ' off' : ''}` }, `${status.off ? 'Світла немає' : 'Світло є'} ${status.until}`));
    nodes.push(svg('text', { x: 200, y: 252, class: 'c3' }, `черга ${queue}`));
  } else {
    nodes.push(svg('text', { x: 200, y: 238, class: 'c3' }, dateLabel));
  }
  ring.replaceChildren(...nodes);
  ring.setAttribute('aria-label', status ? `Зараз ${time}. ${status.off ? 'Світла немає' : 'Світло є'} ${status.until}, черга ${queue}` : `Зараз ${time}, ${dateLabel}`);
}

// ---- Schedule -----------------------------------------------------------------------------

let queue = new URLSearchParams(location.search).get('queue') ?? localStorage.getItem('zap.queue') ?? '';

async function showSchedule() {
  const result = $('result');
  const now = kyivParts();
  const todayLabel = new Date().toLocaleDateString('uk-UA', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'Europe/Kyiv' });
  for (const b of $('queues').querySelectorAll('button')) b.setAttribute('aria-pressed', String(b.textContent === queue));
  if (!queue) {
    drawRing(now.minutes, todayLabel);
    result.replaceChildren(el('p', { className: 'muted' }, 'Знайдіть адресу або оберіть чергу, щоб побачити графік.'));
    return;
  }
  let data: ScheduleResponse;
  try {
    const res = await fetch(`/api/v1/schedule?queue=${encodeURIComponent(queue)}`);
    if (!res.ok) throw new Error(String(res.status));
    data = await res.json();
  } catch {
    drawRing(now.minutes, todayLabel);
    result.replaceChildren(el('p', { className: 'muted' }, 'Не вдалося завантажити графік. Спробуйте за хвилину.'));
    return;
  }
  const days = data.days.filter((d) => d.date >= now.date);
  const today = days.find((d) => d.date === now.date);
  const nodes: Node[] = [];

  if (today) {
    const s = slots(today.queues[queue] ?? []);
    const i = Math.floor(now.minutes / 30);
    let j = i;
    while (j < 48 && s[j] === s[i]) j++;
    const until = j >= 48 ? 'до кінця доби' : `до ${hhmm(j)}`;
    let k = j;
    while (k < 48 && s[k] === s[j]) k++;
    const next = j >= 48 ? '' : `Далі ${s[j] ? 'без світла' : 'світло'} з ${hhmm(j)} до ${k >= 48 ? '24:00' : hhmm(k)}`;
    drawRing(now.minutes, todayLabel, s, { off: s[i], until });
    nodes.push(el('div', { className: `status${s[i] ? ' off' : ''}` },
      el('strong', {}, `${s[i] ? 'Світла немає' : 'Світло є'} ${until}`), el('span', {}, next || `Черга ${queue}`)));
  } else {
    drawRing(now.minutes, todayLabel);
  }
  for (const d of days) {
    const off = d.queues[queue] ?? [];
    const [name, label] = dayName(d.date, now.date);
    const bar = el('div', { className: 'bar' }, ...runs(slots(off)).map(([a, b, o]) => {
      const seg = el('div', { className: `seg${o ? ' off' : ''}` });
      seg.style.flex = String(b - a);
      return seg;
    }));
    if (d.date === now.date) {
      const marker = el('div', { className: 'now' });
      marker.style.left = `calc(${(now.minutes / 1440) * 100}% - 1.5px)`;
      bar.append(marker);
    }
    nodes.push(el('div', { className: 'day' },
      el('div', { className: 'day-label' }, name, el('i', {}, label)),
      bar,
      el('div', { className: 'ticks' }, ...['00', '06', '12', '18', '24'].map((t) => el('span', {}, t))),
      el('p', { className: 'offlist' }, off.length ? `Без світла: ${off.map(([a, b]) => `${a}–${b}`).join(', ')}` : 'Відключень не заплановано')));
  }
  if (!days.some((d) => d.date > now.date)) nodes.push(el('p', { className: 'muted day' }, 'Графік на завтра ще не опубліковано.'));
  const t = new Date(data.fetchedAt).toLocaleTimeString('uk-UA', { hour: '2-digit', minute: '2-digit', timeZone: 'Europe/Kyiv' });
  nodes.push(el('p', { className: 'muted day' }, `Оновлено о ${t}${data.stale ? ' (zoe.com.ua зараз недоступний)' : ''}`));
  result.replaceChildren(...nodes);
}

function pick(q: string) {
  queue = q;
  localStorage.setItem('zap.queue', q);
  void showSchedule();
}

$('queues').append(...QUEUES.map((q) => {
  const b = el('button', { type: 'button', textContent: q });
  b.addEventListener('click', () => pick(q));
  return b;
}));

// ---- Address search -----------------------------------------------------------------------

let timer: ReturnType<typeof setTimeout> | undefined;
let controller: AbortController | undefined;
$<HTMLInputElement>('q').addEventListener('input', (e) => {
  clearTimeout(timer);
  const text = (e.target as HTMLInputElement).value.trim();
  timer = setTimeout(async () => {
    const list = $('matches');
    if (text.length < 3) { list.replaceChildren(); return; }
    controller?.abort();
    controller = new AbortController();
    try {
      const res = await fetch(`/api/v1/addresses?q=${encodeURIComponent(text)}`, { signal: controller.signal });
      const { matches } = (await res.json()) as { matches: Match[] };
      list.replaceChildren(...(matches.length ? matches.slice(0, 8) : []).map((m) => {
        const b = el('button', { type: 'button' }, `${m.street}, ${m.house}`,
          m.queue ? el('b', {}, m.queue) : el('i', {}, 'не вимикається за графіком'));
        b.addEventListener('click', () => { list.replaceChildren(); if (m.queue) pick(m.queue); });
        return el('li', {}, b);
      }));
      if (!matches.length) list.replaceChildren(el('li', { className: 'muted' }, 'Нічого не знайдено. Спробуйте лише назву вулиці й номер.'));
    } catch { /* aborted or offline */ }
  }, 300);
});

void showSchedule();
setInterval(() => void showSchedule(), 60_000);
