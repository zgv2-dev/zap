const kyivDay = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Kyiv', year: 'numeric', month: '2-digit', day: '2-digit' });

/** ISO date (yyyy-mm-dd) in Kyiv, shifted by [offsetDays]. */
export function kyivDate(offsetDays = 0, now = new Date()): string {
  const d = new Date(`${kyivDay.format(now)}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + offsetDays);
  return d.toISOString().slice(0, 10);
}

/** Yesterday, today and tomorrow in Kyiv: the widget's timeline reaches 12 h back. */
export const scheduleDates = (now = new Date()) => [-1, 0, 1].map((o) => kyivDate(o, now));
