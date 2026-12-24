// Builds the app and tray icons of every product.
//
//   node scripts/icons/build-app-icons.mjs          write the files
//   node scripts/icons/build-app-icons.mjs --check  fail if any file is out of date
//
// Source: icons/src/apps.json: { "<product>": { label, mark, color } }.
// A new product needs its kanji in scripts/xaml/text-outlines.json first
// (npm run xaml:outline).
//
// Writes:
//   icons/apps/{light,dark}/<product>-{win,mac,lin}{,-16}.svg
//   icons/apps/png/<product>-<size>.png          the Windows plate, 16 to 512
//   icons/apps/png/<product>-tray-{dark,light}-<size>.png
//   icons/apps/ico/<product>.ico                 app and window icon
//   icons/apps/ico/<product>-tray-{dark,light}.ico  for a dark or light taskbar
//   the icons drawn inline in components/AppIcons
import { readFileSync, writeFileSync, existsSync, mkdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { textSegs, svgPath } from './outline.mjs';
import { rect, draw, png, ico, samePixels } from './raster.mjs';
import { fmt } from '../xaml/svg.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const check = process.argv.includes('--check');
const apps = JSON.parse(readFileSync(join(root, 'icons/src/apps.json'), 'utf8'));

const PLATE = '#0d0e12', PAPER = '#f2ede6', INK = '#07080b', EDGE = '#34363f';
// Each platform's plate on the 64 grid: margin, corner and kanji size.
const PLATFORM = {
  win: { inset: 3, corner: 2.5, kanji: 29 },
  mac: { inset: 6, corner: 11.5, kanji: 26 },
  lin: { inset: 4, corner: 6, kanji: 28 },
};
const CORNER_16 = { win: 0, mac: 12, lin: 4 };
const APP_SIZES = [16, 20, 24, 32, 48, 64, 128, 256, 512];
const TRAY_SIZES = [16, 20, 24, 32];

const stale = [];
function put(rel, data) {
  const file = join(root, rel);
  const old = existsSync(file) ? readFileSync(file) : null;
  const same = old && (typeof data === 'string' ? old.toString('utf8') === data : samePixels(old, data));
  if (same) return;
  if (check) return stale.push(rel);
  mkdirSync(dirname(file), { recursive: true });
  writeFileSync(file, data);
}

// The mark, centred on (cx, cy). Two kanji share the width of one and a third.
const mark = (text, size, cx, cy) => {
  const s = text.length > 1 ? size * 0.66 : size;
  return textSegs({ text, x: cx, y: cy + s * 0.36, size: s });
};

/** Shapes of the full drawing: plate, kanji, product square. */
function full({ mark: text, color }, platform) {
  const { inset, corner, kanji } = PLATFORM[platform];
  const w = 64 - inset * 2, sq = w * 0.09, at = 64 - inset - w * 0.1 - sq;
  return [
    { segs: rect(inset, inset, w, w, corner), plate: [inset, w, corner], fill: PLATE },
    { segs: mark(text, kanji, 32, 32), fill: PAPER },
    { segs: rect(at, at, sq, sq), box: [at, sq], fill: color },
  ];
}
/** Below 32 px the plate fills the canvas and the first kanji fills the plate. */
function small({ mark: text, color }, platform, px = 16) {
  const unit = 64 / px, sq = Math.max(3, Math.round(px * 0.18)) * unit;
  return [
    { segs: rect(0, 0, 64, 64, CORNER_16[platform]), plate: [0, 64, CORNER_16[platform]], fill: PLATE },
    { segs: mark([...text][0], 45, 28.5, 28.5), fill: PAPER },
    { segs: rect(64 - sq, 64 - sq, sq, sq), box: [64 - sq, sq], fill: color },
  ];
}
const tray = ({ mark: text }, fill) => [{ segs: mark([...text][0], 64, 32, 32), fill }];

const n = (v) => fmt(Math.round(v * 10) / 10);
function svg(shapes, size, label, edge) {
  const body = shapes.map(({ segs, plate, box, fill }) => {
    if (plate) {
      // A plate that fills the canvas has its edge inside: one pixel at 16 px.
      const [at, w, r] = plate, line = edge !== 'none' && !at ? 4 : 0, e = line / 2;
      return `<rect x="${n(at + e)}" y="${n(at + e)}" width="${n(w - line)}" height="${n(w - line)}" rx="${r}" fill="${fill}" stroke="${edge}"${line ? ` stroke-width="${line}"` : ''}/>`;
    }
    if (box) return `<rect x="${n(box[0])}" y="${n(box[0])}" width="${n(box[1])}" height="${n(box[1])}" fill="${fill}"/>`;
    return `<path d="${svgPath(segs)}" fill="${fill}"/>`;
  }).join('');
  return `<svg class="ap9" width="${size}" height="${size}" viewBox="0 0 64 64" role="img" aria-label="${label} app">${body}</svg>`;
}
const file = (s) => `<?xml version="1.0" encoding="UTF-8"?>\n${s.replace('<svg ', '<svg xmlns="http://www.w3.org/2000/svg" ')}\n`;

for (const [name, app] of Object.entries(apps)) {
  for (const platform of Object.keys(PLATFORM)) {
    for (const [theme, edge] of [['light', 'none'], ['dark', EDGE]]) {
      put(`icons/apps/${theme}/${name}-${platform}.svg`, file(svg(full(app, platform), 64, app.label, edge)));
      put(`icons/apps/${theme}/${name}-${platform}-16.svg`, file(svg(small(app, platform), 16, app.label, edge)));
    }
  }
  const image = (shapes, size) => ({ size, data: png(draw(shapes, size, 64), size) });
  const plates = APP_SIZES.map((size) => image(size < 32 ? small(app, 'win', size) : full(app, 'win'), size));
  for (const { size, data } of plates) put(`icons/apps/png/${name}-${size}.png`, data);
  put(`icons/apps/ico/${name}.ico`, ico(plates.filter(({ size }) => [16, 20, 24, 32, 48, 64, 256].includes(size))));
  for (const [bar, fill] of [['dark', PAPER], ['light', INK]]) {
    const icons = TRAY_SIZES.map((size) => image(tray(app, fill), size));
    for (const { size, data } of icons) put(`icons/apps/png/${name}-tray-${bar}-${size}.png`, data);
    put(`icons/apps/ico/${name}-tray-${bar}.ico`, ico(icons));
  }
}

// The showcase and its snippet draw the same icons inline; the plate's margin
// tells the platform.
const byLabel = new Map(Object.values(apps).map((app) => [app.label, app]));
const byInset = { 3: 'win', 6: 'mac', 4: 'lin' };
for (const page of ['preview.html', 'snippet.html']) {
  const rel = `components/AppIcons/${page}`;
  put(rel, readFileSync(join(root, rel), 'utf8').replace(/<svg class="ap9" width="(\d+)"[^>]*aria-label="([^"]*) app">\s*<rect x="([\d.]+)"[^>]*>[\s\S]*?<\/svg>/g, (all, size, label, x) => {
    const app = byLabel.get(label);
    const edge = all.match(/stroke="([^"]*)"/)[1];
    if (!app) throw new Error(`${rel}: ${label} is not in icons/src/apps.json`);
    return svg(size < 32 ? small(app, byInset[x] ?? 'win', Number(size)) : full(app, byInset[x] ?? 'win'), size, label, edge);
  }));
}

if (check && stale.length) {
  console.error(`app icons: ${stale.length} files out of date with icons/src/apps.json (first: ${stale[0]}). Run npm run icons`);
  process.exit(1);
}
console.log(`app icons: ${Object.keys(apps).length} products${check ? ', up to date' : ''}`);
