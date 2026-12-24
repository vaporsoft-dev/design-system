// Cuts the Japanese font into slices for the web, so a page with one kanji
// loads a few KB and not the whole font: fonts/NotoSansJP-Bold-<n>.woff2 and
// their @font-face rules in css/src/00-fonts.css.
//
// Slice 0 holds the characters the design system itself shows, which is all a
// page of it loads. The others hold the rest in the order of Unicode, a few
// hundred each. A character that two rules name comes from the later one, so
// slice 0 is last and the ranges of the others can run across it.
//
//   node scripts/fonts/slice-kanji.mjs     after a change to the font or when the design system shows new characters
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import subsetFont from 'subset-font';

const root = path.join(path.dirname(fileURLToPath(import.meta.url)), '../..');
const source = fs.readFileSync(path.join(root, 'platforms/xaml/fonts/NotoSansJP/NotoSansJP-Bold.ttf'));
const SLICES = 10;

/** The characters a TrueType font has, read from its cmap table (format 4 or 12). */
function charactersOf(font) {
  const tables = font.readUInt16BE(4);
  let cmap = 0;
  for (let i = 0; i < tables; i++) if (font.toString('latin1', 12 + i * 16, 16 + i * 16) === 'cmap') cmap = font.readUInt32BE(20 + i * 16);
  const found = new Set();
  for (let i = 0; i < font.readUInt16BE(cmap + 2); i++) {
    const at = cmap + font.readUInt32BE(cmap + 8 + i * 8);
    const format = font.readUInt16BE(at);
    if (format === 12) {
      for (let g = 0; g < font.readUInt32BE(at + 12); g++) {
        const [from, to] = [font.readUInt32BE(at + 16 + g * 12), font.readUInt32BE(at + 20 + g * 12)];
        for (let c = from; c <= to; c++) found.add(c);
      }
    } else if (format === 4) {
      const n = font.readUInt16BE(at + 6);
      for (let g = 0; g < n; g += 2) {
        const [to, from] = [font.readUInt16BE(at + 14 + g), font.readUInt16BE(at + 16 + n + g)];
        for (let c = from; c <= to && c < 0xffff; c++) found.add(c);
      }
    }
  }
  return found;
}

const files = (dir, want) => fs.readdirSync(path.join(root, dir), { recursive: true }).map(String).filter((f) => want.test(f)).map((f) => path.join(root, dir, f));
const shown = [...files('components', /(preview|snippet)\.html$/), ...files('css/src', /\.css$/), path.join(root, 'scripts/sections.json')]
  .map((f) => fs.readFileSync(f, 'utf8')).join('');

const all = [...charactersOf(source)].sort((a, b) => a - b);
const own = all.filter((c) => c >= 0x3000 && shown.includes(String.fromCodePoint(c)));
const rest = all.filter((c) => !own.includes(c));
const hex = (c) => c.toString(16).toUpperCase();
const size = Math.ceil(rest.length / SLICES);

const slices = Array.from({ length: SLICES }, (_, i) => rest.slice(i * size, (i + 1) * size)).map((chars, i) => ({ n: i + 1, chars, range: `U+${hex(chars[0])}-${hex(chars.at(-1))}` }));
slices.push({ n: 0, chars: own, range: own.map((c) => `U+${hex(c)}`).join(',') });

for (const f of files('fonts', /^NotoSansJP-Bold.*\.woff2$/)) fs.rmSync(f);
const rules = await Promise.all(slices.map(async ({ n, chars, range }) => {
  const woff2 = await subsetFont(source, String.fromCodePoint(...chars), { targetFormat: 'woff2', preserveNameIds: [13, 14, 16, 17] });
  fs.writeFileSync(path.join(root, `fonts/NotoSansJP-Bold-${n}.woff2`), woff2);
  console.log(`slice ${n}: ${chars.length} characters, ${(woff2.length / 1024).toFixed(0)} KB`);
  return `@font-face{font-family:"Noto Sans JP";font-weight:700;font-display:swap;src:url("../fonts/NotoSansJP-Bold-${n}.woff2") format("woff2");unicode-range:${range}}`;
}));

const css = path.join(root, 'css/src/00-fonts.css');
const kept = fs.readFileSync(css, 'utf8').split('\n').filter((l) => l && !l.includes('"Noto Sans JP"'));
fs.writeFileSync(css, `${[...kept, ...rules].join('\n')}\n`);
