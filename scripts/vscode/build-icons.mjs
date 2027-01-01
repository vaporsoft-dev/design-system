// Builds the two icons of Kiwame, the extension for VS Code, from its mark in components/ProductMark:
//   platforms/vscode/kiwame.svg  its kanji alone in one colour, 24 px, for the bar at the side
//   platforms/vscode/kiwame.png  the mark on its dark tile, 256 px, for the list of extensions
//
//   node scripts/vscode/build-icons.mjs          writes both files
//   node scripts/vscode/build-icons.mjs --check  stops when they don't match the mark
import { readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { absolutize, bounds, transformSegs } from '../xaml/svg.mjs';
import { svgPath } from '../icons/outline.mjs';
import { draw, png, rect, samePixels } from '../icons/raster.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const read = (file) => readFileSync(join(root, file));
const mark = read('components/ProductMark/preview.html').toString().match(/<span class="pm"[^>]*data-mark="kiwame"[^>]*>\s*(<svg[\s\S]*?<\/svg>)/)[1];
const [, x, y, scale, d] = mark.match(/<path transform="translate\((\S+) (\S+)\) scale\((\S+) [^)]*\)" d="([^"]*)"/);
const kanji = transformSegs(absolutize(d), { a: Number(scale), d: -Number(scale), e: Number(x), f: Number(y) });

const BAR = 24, WIDE = 21.5; // the kanji's longer side in the bar, as wide as VS Code's own icons
const box = bounds(kanji), k = WIDE / Math.max(box.x1 - box.x0, box.y1 - box.y0);
const small = transformSegs(kanji, { a: k, d: k, e: BAR / 2 - k * (box.x0 + box.x1) / 2, f: BAR / 2 - k * (box.y0 + box.y1) / 2 });

const colors = new Map(JSON.parse(read('tokens/tokens.json')).color.tokens.map((t) => [t.name, t.value.dark]));
const fill = { tile: colors.get('well'), car: colors.get('carmine'), ink: colors.get('ink') };
const shapes = [...mark.matchAll(/<rect ([^>]*)class="vs-logo-(\w+)"/g)].map(([, a, part]) => {
  const n = (name) => Number(a.match(new RegExp(`\\b${name}="([^"]*)"`))?.[1] ?? 0);
  return { segs: rect(n('x'), n('y'), n('width'), n('height'), n('rx')), fill: fill[part] };
});

const files = {
  'kiwame.svg': Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${BAR}" height="${BAR}" viewBox="0 0 ${BAR} ${BAR}"><path d="${svgPath(small)}" fill="currentColor"/></svg>\n`),
  'kiwame.png': png(draw([...shapes, { segs: kanji, fill: fill.ink }], 256, 64), 256),
};
for (const [name, data] of Object.entries(files)) {
  const file = `platforms/vscode/${name}`;
  if (!process.argv.includes('--check')) writeFileSync(join(root, file), data);
  else if (!(name.endsWith('.png') ? samePixels(read(file), data) : read(file).equals(data))) {
    console.error(`${file} is out of date: run npm run vscode and commit`);
    process.exit(1);
  }
}
console.log('Icons for VS Code: Kiwame.');
