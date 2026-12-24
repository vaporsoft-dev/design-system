// Builds the 32 and 16 px masters of the folders and places.
//
//   node scripts/icons/build-folder-icons.mjs          write the files
//   node scripts/icons/build-folder-icons.mjs --check  fail if any file is out of date
//
// Source: icons/src/folders.json. A folder keeps its shape and its colours from
// the 64 px master; at 32 px its emblem is the 16 px master of the glyph, and at
// 16 px a mark drawn in whole pixels. Drives and devices have a drawing of their
// own for each size, in the colours of the light master; the dark ones follow.
// Also writes the small sizes shown in components/{FolderIcons,PlaceIcons}.
import { existsSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { pixelFit } from './pixel-fit.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const check = process.argv.includes('--check');
const read = (rel) => readFileSync(join(root, rel), 'utf8');
const src = JSON.parse(read('icons/src/folders.json'));

const stale = [];
function put(rel, text) {
  const file = join(root, rel);
  if (existsSync(file) && readFileSync(file, 'utf8') === text) return;
  if (check) stale.push(rel);
  else writeFileSync(file, text);
}

const PLATE = { 32: ['M2 5h10l2 2h16v21H2z', 'M2 10h28v18H2z'], 16: ['M1 2h5l1 1h8v11H1z', 'M1 5h14v9H1z'] };
const PAPER = '#ffffff';

const groups = new Map();
function emblem(ref, size) {
  const [group, name] = ref.split('/');
  if (!groups.has(group)) groups.set(group, JSON.parse(read(`icons/src/glyphs/${group}.json`)));
  const value = groups.get(group)[name];
  if (!value) throw new Error(`icons/src/folders.json: there is no glyph ${ref}`);
  return size === 24 ? [value].flat()[0] : Array.isArray(value) ? value[1] : pixelFit(value);
}

// Rows of # and . as one path of whole pixels, centred on the front of the folder.
function mark(name, rows) {
  const width = rows[0].length;
  if (rows.length > 7 || width > 12 || width % 2 || rows.some((r) => r.length !== width)) throw new Error(`${name}: a mark has at most 7 rows of one even width, 12 at most`);
  const [left, top] = [8 - width / 2, 6 + Math.floor((7 - rows.length) / 2)];
  const runs = rows.flatMap((row, y) => [...row.matchAll(/#+/g)].map((m) => `M${left + m.index} ${top + y}h${m[0].length}v1h-${m[0].length}z`));
  return `<path d="${runs.join('')}" fill="${PAPER}"/>`;
}

// The inner markup of one size, in the colours of the light master.
function draw(name, icon, size, folder, colours) {
  if (!folder) return icon[size];
  const plate = PLATE[size].slice(0, icon.open ? 1 : 2).map((d, i) => `<path d="${d}" fill="${colours[i]}"/>`).join('');
  if (!icon.emblem) return plate + (icon[size] || '');
  if (size === 16) return plate + mark(name, icon.mark);
  return `${plate}<svg x="8" y="11" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="${PAPER}" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" style="color:${PAPER}">${emblem(icon.emblem, 16)}</svg>`;
}

const COLOUR = /#[0-9a-f]{6}/g;
// The colour variables of the web, so that the pages follow the theme.
const css = read('css/src/00-base.css');
const variable = new Map([...css.match(/--fo-paper:#ffffff[^}]*/)[0].matchAll(/(--fo-[a-z-]+):(#[0-9a-f]{6})/g)].map(([, name, hex]) => [hex, `var(${name})`]));
variable.set('#1147a4', 'var(--fo-co-b)').set('#a11f31', 'var(--fo-car)');

const shown = { folders: [], places: [] };
let count = 0;
for (const set of ['folders', 'places']) {
  const names = Object.keys(src[set]);
  const masters = readdirSync(join(root, `icons/${set}/light`)).filter((f) => !/-(16|32)\.svg$/.test(f)).map((f) => f.slice(0, -4));
  const missing = masters.filter((n) => !names.includes(n)).concat(names.filter((n) => !masters.includes(n)));
  if (missing.length) throw new Error(`icons/src/folders.json and icons/${set}/light differ: ${missing.join(', ')}`);
  for (const name of masters) {
    const [light, dark] = ['light', 'dark'].map((theme) => read(`icons/${set}/${theme}/${name}.svg`));
    const [ink, night] = [light, dark].map((t) => t.match(COLOUR));
    const turn = new Map(ink.map((c, i) => [c, night[i]]));
    const own = src[set][name];
    const icon = own.like ? src[own.like.split('/')[0]][own.like.split('/')[1]] : own;
    if (icon.emblem && !light.includes(emblem(icon.emblem, 24))) throw new Error(`icons/${set}/light/${name}.svg does not carry the glyph ${icon.emblem}`);
    const folder = light.includes('M4 10h20l4 4h32v42H4z');
    const label = light.match(/aria-label="([^"]*)"/)[1];
    const css = light.match(/class="([^"]*)"/)[1];
    const both = [];
    for (const size of [32, 16]) {
      const markup = draw(name, icon, size, folder, ink);
      const open = (rest) => `<svg ${rest}class="${css}" width="${size}" height="${size}" viewBox="0 0 ${size} ${size}" role="img" aria-label="${label}">`;
      const themed = (map) => markup.replace(COLOUR, (c) => { if (!map.has(c)) throw new Error(`${set}/${name}: ${c} is not in its 64 px master`); return map.get(c); });
      put(`icons/${set}/light/${name}-${size}.svg`, `<?xml version="1.0" encoding="UTF-8"?>\n${open('xmlns="http://www.w3.org/2000/svg" ')}${markup}</svg>\n`);
      put(`icons/${set}/dark/${name}-${size}.svg`, `<?xml version="1.0" encoding="UTF-8"?>\n${open('xmlns="http://www.w3.org/2000/svg" ')}${themed(turn)}</svg>\n`);
      both.push(`${open('')}${themed(variable)}</svg>`);
      count += 2;
    }
    shown[set].push(`<span>${both.join('')}</span>`);
  }
}

// The pages: a strip with both sizes after the big drawings.
for (const [set, comp] of [['folders', 'FolderIcons'], ['places', 'PlaceIcons']]) {
  const rel = `components/${comp}/preview.html`;
  const strip = /(<span class="cap"><b>\d+<\/b>32 and 16 px masters<\/span><div class="rw"><div class="i9-sm">).*?(<\/div><\/div><\/div>)/s;
  const html = read(rel);
  if (!strip.test(html)) throw new Error(`${rel} has no strip for the small sizes`);
  put(rel, html.replace(strip, (all, open, close) => open + shown[set].join('') + close));
}

if (check && stale.length) {
  console.error(`folder icons: ${stale.length} files out of date with icons/src/folders.json (first: ${stale[0]}). Run node scripts/icons/build-folder-icons.mjs`);
  process.exit(1);
}
console.log(`folder icons: ${count} small masters${check ? ', up to date' : ''}`);
