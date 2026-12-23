// Website script: Android download link, address search and the live schedule for a queue.

type Interval = [from: string, to: string];
interface Day { date: string; source: string; queues: Record<string, Interval[]> }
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
    $('android-version').textContent = `Завантажити APK · ${versionName}`;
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

// ---- Schedule -----------------------------------------------------------------------------

let queue = new URLSearchParams(location.search).get('queue') ?? localStorage.getItem('zap.queue') ?? '';

async function showSchedule() {
  const result = $('result');
  for (const b of $('queues').querySelectorAll('button')) b.setAttribute('aria-pressed', String(b.textContent === queue));
  if (!queue) { result.replaceChildren(el('p', { className: 'muted' }, 'Знайдіть адресу або оберіть чергу.')); return; }
  let data: ScheduleResponse;
  try {
    const res = await fetch(`/api/v1/schedule?queue=${encodeURIComponent(queue)}`);
    if (!res.ok) throw new Error(String(res.status));
    data = await res.json();
  } catch {
    result.replaceChildren(el('p', { className: 'muted' }, 'Не вдалося завантажити графік. Спробуйте за хвилину.'));
    return;
  }
  const now = kyivParts();
  const days = data.days.filter((d) => d.date >= now.date);
  const today = days.find((d) => d.date === now.date);
  const nodes: Node[] = [];

  if (today) {
    const s = slots(today.queues[queue] ?? []);
    const i = Math.floor(now.minutes / 30);
    let j = i;
    while (j < 48 && s[j] === s[i]) j++;
    const until = j >= 48 ? 'до кінця доби' : `до ${String(Math.floor(j / 2)).padStart(2, '0')}:${j % 2 ? '30' : '00'}`;
    nodes.push(el('div', { className: `status${s[i] ? ' off' : ''}` },
      el('strong', {}, s[i] ? 'Світла немає' : 'Світло є'), el('span', {}, `${until} · черга ${queue}`)));
  }
  for (const d of days) {
    const off = d.queues[queue] ?? [];
    const s = slots(off);
    const [name, label] = dayName(d.date, now.date);
    const bar = el('div', { className: 'bar' }, ...s.map((o) => el('div', { className: `seg${o ? ' off' : ''}` })));
    if (d.date === now.date) {
      const marker = el('div', { className: 'now' });
      marker.style.left = `calc(${(now.minutes / 1440) * 100}% - 2.5px)`;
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
  nodes.push(el('p', { className: 'muted day' }, `Оновлено о ${t}${data.stale ? ' (джерела зараз недоступні)' : ''}`));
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
