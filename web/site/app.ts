// Website script: Android download link and the 24-hour ring with an example day.

const $ = (id: string) => document.getElementById(id)!;

// ---- Android download ---------------------------------------------------------------------

fetch('/api/android/svitlograph.json', { cache: 'no-store' })
  .then((r) => r.json())
  .then(({ versionName, apk }: { versionName: string; apk: string }) => {
    ($('android') as HTMLAnchorElement).href = `/api/android/${encodeURIComponent(apk)}`;
    $('android-version').textContent = `Версія ${versionName}. `;
  })
  .catch(() => {});

// ---- 24-hour ring -------------------------------------------------------------------------

/** Example outages shown on the ring, in half-hour slots: 06:00–10:00 and 14:00–18:00. */
const EXAMPLE_OFF: [from: number, to: number][] = [[12, 20], [28, 36]];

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

const kyivMinutes = () => {
  const [h, m] = new Intl.DateTimeFormat('en-GB', { timeZone: 'Europe/Kyiv', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })
    .format(new Date()).split(':').map(Number);
  return h * 60 + m;
};

function drawRing() {
  const minutes = kyivMinutes();
  const s = Array.from({ length: 48 }, (_, i) => EXAMPLE_OFF.some(([a, b]) => i >= a && i < b));
  const gap = 6; // minutes of empty space between runs
  const nodes: SVGElement[] = runs(s).map(([a, b, off]) =>
    svg('path', { d: arc(a * 30 + gap, b * 30 - gap, 160), class: `arc ${off ? 'off' : 'on'}` }));
  for (let h = 0; h < 24; h += 3) {
    const [x, y] = polar(h * 60, 126);
    nodes.push(svg('text', { x: x.toFixed(1), y: (y + 5).toFixed(1), class: 'h' }, String(h).padStart(2, '0')));
  }
  const [x1, y1] = polar(minutes, 136);
  const [x2, y2] = polar(minutes, 190);
  nodes.push(svg('line', { x1, y1, x2, y2, class: 'hand' }));

  const i = Math.floor(minutes / 30);
  let j = i;
  while (j < 48 && s[j] === s[i]) j++;
  const status = `${s[i] ? 'Світла немає' : 'Світло є'} ${j >= 48 ? 'до кінця доби' : `до ${hhmm(j)}`}`;
  const time = `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
  nodes.push(svg('text', { x: 200, y: 196, class: 'c1' }, time));
  nodes.push(svg('text', { x: 200, y: 228, class: `c2${s[i] ? ' off' : ''}` }, status));
  nodes.push(svg('text', { x: 200, y: 252, class: 'c3' }, 'приклад графіка'));
  const ring = $('ring');
  ring.replaceChildren(...nodes);
  ring.setAttribute('aria-label', `Приклад графіка на добу. Зараз ${time}: ${status.toLowerCase()}.`);
}

drawRing();
setInterval(drawRing, 30_000);
