// Builds platforms/vscode/marks.woff, the four marks of a commit as an icon font, and marks.json, which says
// where each one stands. VS Code only takes icons from a font for its status bar and its lists.
//
//   node scripts/vscode/build-marks.mjs          writes both files
//   node scripts/vscode/build-marks.mjs --check  stops when they don't match the outlines
//
// The outlines are in marks.json beside this script: 16 px paths, cut from the fonts/ of this repo (Noto Sans JP
// Bold, SIL Open Font License 1.1) and set in their frames, with no overlaps and only straight and quadratic lines.
import { readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const out = join(here, '../../platforms/vscode');
const FIRST = 0xe001;
const UNIT = 100; // font units for each pixel, so the paths' two decimals fit exactly
const EM = 16 * UNIT;

/** An SVG path as contours of points in font units, y upwards. */
function contours(path) {
  const all = [];
  for (const [, command, rest] of path.matchAll(/([A-Z])([^A-Z]*)/g)) {
    const n = (rest.match(/-?[\d.]+/g) || []).map((v) => Math.round(v * UNIT));
    const at = (i, on) => ({ x: n[i], y: EM - n[i + 1], on });
    if (command === 'M') all.push([at(0, true)]);
    else if (command === 'L') all.at(-1).push(at(0, true));
    else if (command === 'Q') all.at(-1).push(at(0, false), at(2, true));
    else if (command !== 'Z') throw new Error(`marks.json: the path command ${command} is not supported`);
  }
  // A path that ends where it began says that point twice.
  for (const c of all) if (c.length > 1 && c.at(-1).on && c.at(-1).x === c[0].x && c.at(-1).y === c[0].y) c.pop();
  return all;
}

const bytes = (...parts) => Buffer.concat(parts.map(([size, ...values]) => {
  const b = Buffer.alloc(size * values.length);
  values.forEach((v, i) => b.writeUIntBE(v < 0 ? v + 2 ** (8 * size) : v, i * size, size));
  return b;
}));
const u16 = (...v) => bytes([2, ...v]);
const u32 = (...v) => bytes([4, ...v]);
const padded = (b) => Buffer.concat([b, Buffer.alloc(-b.length & 3)]);
const sum = (b) => { let s = 0; for (let i = 0; i < b.length; i += 4) s = (s + b.readUInt32BE(i)) >>> 0; return s; };

function glyph(path) {
  const c = contours(path), points = c.flat();
  const xs = points.map((p) => p.x), ys = points.map((p) => p.y);
  const box = [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
  let end = -1;
  const ends = c.map((k) => (end += k.length));
  const steps = (v) => v.map((n, i) => n - (i ? v[i - 1] : 0));
  const data = Buffer.concat([u16(c.length, ...box), u16(...ends), u16(0), Buffer.from(points.map((p) => Number(p.on))), u16(...steps(xs)), u16(...steps(ys))]);
  return { data: padded(data), box, points: points.length, contours: c.length };
}

/** The font file: a WOFF whose tables are stored as they are, so every version of Node writes the same bytes. */
export function font(paths) {
  const empty = { data: Buffer.alloc(0), box: [0, 0, 0, 0], points: 0, contours: 0 };
  const glyphs = [empty, ...paths.map(glyph)];
  const n = glyphs.length, last = FIRST + paths.length - 1;
  const offsets = glyphs.reduce((o, g) => [...o, o.at(-1) + g.data.length], [0]);
  const names = [[0, 'Outlines from Noto Sans JP. Copyright 2014-2021 Adobe (http://www.adobe.com/)'], [1, 'Vaporsoft Marks'], [2, 'Regular'], [3, 'Vaporsoft Marks 1'], [4, 'Vaporsoft Marks'], [5, 'Version 1.000'], [6, 'VaporsoftMarks'],
    [13, 'This font is licensed under the SIL Open Font License, Version 1.1.'], [14, 'https://openfontlicense.org']];
  const texts = names.map(([, t]) => Buffer.from(t, 'utf16le').swap16());
  const name = Buffer.concat([u16(0, n && names.length, 6 + 12 * names.length),
    ...names.map(([id], i) => u16(3, 1, 0x409, id, texts[i].length, texts.slice(0, i).reduce((s, t) => s + t.length, 0))), ...texts]);
  const tables = {
    'OS/2': Buffer.concat([u16(4, EM, 400, 5, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0), Buffer.alloc(10), u32(0, 0x10000000, 0, 0), Buffer.from('VSFT'), u16(0x40, FIRST, last, EM, 0, 0, EM, 0), u32(1, 0), u16(0, 0, 0, 32, 0)]),
    cmap: Buffer.concat([u16(0, 1, 3, 1), u32(12), u16(4, 32, 0, 4, 4, 1, 0, last, 0xffff, 0, FIRST, 0xffff, 1 - FIRST, 1, 0, 0)]),
    glyf: Buffer.concat(glyphs.map((g) => g.data)),
    head: Buffer.concat([u32(0x10000, 0x10000, 0, 0x5f0f3cf5), u16(3, EM), Buffer.alloc(16), u16(0, 0, EM, EM, 0, 8, 2, 1, 0)]),
    hhea: Buffer.concat([u32(0x10000), u16(EM, 0, 0, EM, 0, 0, EM, 1, 0, 0, 0, 0, 0, 0, 0, n)]),
    hmtx: u16(...glyphs.flatMap((g) => [EM, g.box[0]])),
    loca: u32(...offsets),
    maxp: Buffer.concat([u32(0x10000), u16(n, Math.max(...glyphs.map((g) => g.points)), Math.max(...glyphs.map((g) => g.contours)), 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0)]),
    name,
    post: u32(0x30000, 0, 0, 1, 0, 0, 0, 0),
  };
  const entries = Object.entries(tables).map(([tag, b]) => ({ tag, size: b.length, data: padded(b), check: sum(padded(b)) }));

  // The checksum of the whole font counts the plain header and directory, which a WOFF leaves out.
  const count = entries.length, power = 2 ** Math.floor(Math.log2(count));
  let at = 12 + 16 * count;
  const plain = Buffer.concat([u32(0x10000), u16(count, 16 * power, Math.log2(power), 16 * (count - power)), ...entries.map((e) => {
    const row = Buffer.concat([Buffer.from(e.tag), u32(e.check, at, e.size)]);
    at += e.data.length;
    return row;
  })]);
  const total = at;
  const whole = entries.reduce((s, e) => (s + e.check) >>> 0, sum(plain));
  entries.find((e) => e.tag === 'head').data.writeUInt32BE((0xb1b0afba - whole) >>> 0, 8);

  let place = 44 + 20 * count;
  const directory = entries.map((e) => {
    const row = Buffer.concat([Buffer.from(e.tag), u32(place, e.size, e.size, e.check)]);
    place += e.data.length;
    return row;
  });
  return Buffer.concat([Buffer.from('wOFF'), u32(0x10000, place), u16(count, 0), u32(total), u16(1, 0), u32(0, 0, 0, 0, 0), ...directory, ...entries.map((e) => e.data)]);
}

const marks = JSON.parse(readFileSync(join(here, 'marks.json'), 'utf8'));
const files = {
  'marks.woff': font(Object.values(marks)),
  'marks.json': Buffer.from(`${JSON.stringify(Object.fromEntries(Object.keys(marks).map((k, i) => [k, `\\${(FIRST + i).toString(16).toUpperCase()}`])), null, 2)}\n`),
};
if (process.argv.includes('--check')) {
  const old = Object.keys(files).filter((f) => { try { return !readFileSync(join(out, f)).equals(files[f]); } catch { return true; } });
  if (old.length) {
    console.error(`platforms/vscode/${old.join(' and ')} is out of date: run npm run vscode and commit`);
    process.exit(1);
  }
} else for (const [f, data] of Object.entries(files)) writeFileSync(join(out, f), data);
console.log(`Marks for VS Code: ${Object.keys(marks).length}, ${files['marks.woff'].length} bytes.`);
