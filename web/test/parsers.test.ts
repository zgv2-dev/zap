import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { parseZoe, parseSheet } from '../lib/schedule.js';
import { parseAddresses, search } from '../lib/addresses.js';

const fixture = (name: string) => readFileSync(new URL(`./fixtures/${name}`, import.meta.url), 'utf8');

test('zoe.com.ua posts: first post per date, OFF intervals per queue', () => {
  const days = parseZoe(fixture('outage.html'), ['2026-11-04', '2026-11-05', '2026-11-06']);
  assert.ok(days.size > 0);
  for (const queues of days.values()) {
    assert.ok(Object.keys(queues).every((q) => /^\d\.\d$/.test(q)));
    for (const off of Object.values(queues)) for (const [a, b] of off) assert.match(`${a}-${b}`, /^\d\d:\d\d-\d\d:\d\d$/);
  }
  console.log([...days].map(([d, q]) => `${d}: ${Object.keys(q).length} queues, 1.1=${JSON.stringify(q['1.1'])}`).join('\n'));
});

test('svitlo.zp.ua sheet', () => {
  const days = parseSheet(fixture('gviz_filtered.json'));
  assert.ok(days.size > 0);
  console.log([...days].map(([d, q]) => `${d}: ${Object.keys(q).length} queues`).join('\n'));
});

test('address table and search', () => {
  const rows = parseAddresses(fixture('gas_getData.txt'));
  assert.ok(rows.length > 10_000, `rows: ${rows.length}`);
  const hits = search(rows, 'Патріотична 58А');
  console.log(rows.length, JSON.stringify(hits));
  assert.equal(hits[0]?.queue, '5.1');
  assert.ok(search(rows, 'пр. Соборний 100').length > 0);
});
