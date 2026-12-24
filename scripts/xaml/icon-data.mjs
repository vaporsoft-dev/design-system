// The icons as compact data for vs:Icon on WPF and Avalonia: one line per
// drawing, read and drawn only when an app shows that icon.
//
//   key <tab> width height <tab> shape | shape | …
//   shape: fill;stroke;width;cap;join;miter;opacity;clip;path
//
// A colour is "c" (the control's Foreground), #AARRGGBB, or #light/#dark.
// "?word <tab> names" lists the icons for a word people search with (icons/words.json).
// Empty fields have their usual value: none, 1, Flat, Miter, 4, 1, none.
import { deflateRawSync } from 'node:zlib';
import { fmt, toXamlPath } from './svg.mjs';

export function argb(hex, opacity = 1) {
  const h = hex.toLowerCase();
  if (opacity >= 1) return '#FF' + h.slice(1).toUpperCase();
  const a = Math.round(opacity * 255).toString(16).padStart(2, '0');
  return ('#' + a + h.slice(1)).toUpperCase();
}

const CAP = { square: 'S', round: 'R' }, JOIN = { round: 'R', bevel: 'B' };
const colour = (p) => (!p ? '' : p.kind === 'current' ? 'c' : argb(p.color, p.opacity));
const pair = (a, b) => (a === b ? a : `${a}/${b}`);

function shape(light, dark) {
  const { segs, fillRule, fill, stroke, strokeWidth, cap, join, miter, opacity, clip } = light;
  return [
    pair(colour(fill), colour(dark.fill)), pair(colour(stroke), colour(dark.stroke)),
    stroke && strokeWidth !== 1 ? fmt(strokeWidth) : '', (stroke && CAP[cap]) || '', (stroke && JOIN[join]) || '',
    stroke && miter !== 4 ? fmt(miter) : '', opacity < 1 ? fmt(opacity) : '',
    clip ? [clip.x0, clip.y0, clip.x1 - clip.x0, clip.y1 - clip.y0].map(fmt).join(',') : '',
    toXamlPath(segs, fillRule),
  ].join(';');
}

// The two themes share a drawing and differ in colour; where even the shapes differ, dark gets a line of its own.
const sameShapes = (a, b) => a.items.length === b.items.length && a.items.every((it, i) => {
  const of = (x) => [toXamlPath(x.segs, x.fillRule), x.strokeWidth, x.cap, x.join, x.opacity, JSON.stringify(x.clip), !x.fill, !x.stroke].join();
  return of(it) === of(b.items[i]);
});

function line(key, light, dark = light) {
  if (!sameShapes(light, dark)) return `${line(key, light)}\n${line(`${key}@dark`, dark)}`;
  return `${key}\t${fmt(light.width)} ${fmt(light.height)}\t${light.items.map((it, i) => shape(it, dark.items[i])).join('|')}`;
}

/** [{ key, light, dark? }] with flattened drawings and { word: names } to search by -> the compressed file. */
export function iconData(icons, words) {
  const text = [...icons.map(({ key, light, dark }) => line(key, light, dark)), ...Object.entries(words).map(([word, names]) => `?${word}\t${names}`)].sort().join('\n') + '\n';
  return { text, bytes: deflateRawSync(Buffer.from(text), { level: 9 }) };
}
