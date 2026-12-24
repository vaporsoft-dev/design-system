// Builds every glyph from its source drawing.
//
//   node scripts/icons/build-glyphs.mjs          write the files
//   node scripts/icons/build-glyphs.mjs --check  fail if any file is out of date
//
// Source: icons/src/glyphs/<group>.json, one object per group in display
// order: { "<name>": "<inner SVG markup on the 24 grid>" }. The 16 px master
// is made from it by pixel-fit.mjs, which moves its lines onto whole pixels.
// A value can also be [<24 px markup>, <16 px markup>] when a busy glyph needs
// a simpler drawing at 16 px. Strokes inherit from the root; a filled detail
// is written as fill="currentColor" stroke="none".
//
// Writes, for every glyph:
//   icons/glyphs/{current,light,dark}/<group>/<name>.svg     24 px, stroke 1.5
//   icons/glyphs/{current,light,dark}/<group>/<name>-16.svg  16 px, stroke 2
// and keeps these in step with the source:
//   components/*/{preview,snippet}.html    glyphs drawn inline (a stroke of 2 takes
//                                          the 16 px master, a thinner one the 24)
//   icons/{folders,places}/                the glyph on the front of a folder
//   components/Glyphs<Group>/preview.html  the 24 px grid and the 16 px strip
//   icons/index.html                       the browser page (new names appended)
//   icons/README.md, README.md, docs/DESIGN.md, docs/OVERVIEW.md,
//   components/GlyphRules                  the glyph and icon counts
// The rules every drawing follows are in docs/ICONS.md.
import { readFileSync, writeFileSync, readdirSync, mkdirSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { pixelFit } from './pixel-fit.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const check = process.argv.includes('--check');
const INK = { current: 'currentColor', light: '#07080b', dark: '#f2ede6' };
// Glyph group -> showcase component and the group's title.
export const GROUPS = {
  interface: ['GlyphsInterface', 'Interface'],
  navigation: ['GlyphsNavigation', 'Navigation'],
  editing: ['GlyphsEditing', 'Editing'],
  'files-and-storage': ['GlyphsFiles', 'Files and storage'],
  communication: ['GlyphsCommunication', 'Communication'],
  media: ['GlyphsMedia', 'Media'],
  'devices-and-hardware': ['GlyphsDevices', 'Devices and hardware'],
  'data-and-charts': ['GlyphsCharts', 'Data and charts'],
  development: ['GlyphsDevelopment', 'Development'],
  status: ['GlyphsStatus', 'Status'],
  security: ['GlyphsSecurity', 'Security'],
  commerce: ['GlyphsCommerce', 'Commerce'],
  people: ['GlyphsPeople', 'People'],
  'time-and-weather': ['GlyphsTime', 'Time and weather'],
  'layout-and-windows': ['GlyphsLayout', 'Layout and windows'],
  vaporsoft: ['GlyphsVaporsoft', 'Vaporsoft'],
};

const stale = [];
function put(rel, text) {
  const file = join(root, rel);
  const old = existsSync(file) ? readFileSync(file, 'utf8') : null;
  if (old === text) return;
  if (check) return stale.push(rel);
  mkdirSync(dirname(file), { recursive: true });
  writeFileSync(file, text);
}

const open = (size, ink, rest) =>
  `<svg class="g24" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="${ink}" stroke-width="${size === 16 ? 2 : 1.5}" stroke-linecap="square" stroke-linejoin="miter" ${rest}>`;
const paint = (markup, ink) => markup.replaceAll('currentColor', ink);
const fileSvg = (name, markup, size, ink) =>
  `<?xml version="1.0" encoding="UTF-8"?>\n<svg xmlns="http://www.w3.org/2000/svg" ${open(size, ink, `role="img" aria-label="${name}"`).slice(5)}${paint(markup, ink)}</svg>\n`;
// The drawing inside a built SVG file, or null.
const inner = (rel) => (existsSync(join(root, rel)) ? readFileSync(join(root, rel), 'utf8').match(/<svg[^>]*>(.*)<\/svg>/s)?.[1] : null);
const inline = (markup, size) => `${open(size, 'currentColor', 'aria-hidden="true"')}${markup}</svg>`;

/** [24 px markup, 16 px markup] of a source value. */
export const masters = (value) => (Array.isArray(value) ? value : [value, pixelFit(value)]);

let total = 0;
const symbols = []; // every glyph in one file: <svg class="i"><use href="icons/glyphs.svg#search-16"/></svg>
const groups = {};
// Every drawing a component may hold inline, old and new: markup -> masters.
const known = new Map();
for (const group of Object.keys(GROUPS)) {
  const src = JSON.parse(readFileSync(join(root, 'icons/src/glyphs', `${group}.json`), 'utf8'));
  groups[group] = src;
  for (const [name, value] of Object.entries(src)) {
    const drawn = masters(value);
    const [m24, m16] = drawn;
    const built = `icons/glyphs/current/${group}/${name}`;
    for (const markup of [m24, m16, inner(`${built}.svg`), inner(`${built}-16.svg`)])
      if (markup && !known.has(markup)) known.set(markup, drawn);
    for (const [set, ink] of Object.entries(INK)) {
      put(`icons/glyphs/${set}/${group}/${name}.svg`, fileSvg(name, m24, 24, ink));
      put(`icons/glyphs/${set}/${group}/${name}-16.svg`, fileSvg(name, m16, 16, ink));
    }
    for (const [id, markup, stroke] of [[name, m24, 1.5], [`${name}-16`, m16, 2]])
      symbols.push(`<symbol id="${id}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="${stroke}" stroke-linecap="square">${markup}</symbol>`);
    total++;
  }
  // Files for names that left the source would linger: report them.
  const names = new Set(Object.keys(src));
  for (const f of readdirSync(join(root, 'icons/glyphs/current', group))) {
    const n = f.replace(/(-16)?\.svg$/, '');
    if (!names.has(n)) throw new Error(`icons/glyphs/*/${group}/${f} has no source drawing in icons/src/glyphs/${group}.json`);
  }
}

put('icons/glyphs.svg', `<svg xmlns="http://www.w3.org/2000/svg">\n${symbols.join('\n')}\n</svg>\n`);

// Glyphs drawn inline in components: a changed drawing is copied in, so no
// component keeps an old one. The glyph inside a file icon belongs to
// build-file-icons.mjs and is left alone.
const shown = new Set(Object.values(GROUPS).map(([comp]) => comp));
const refresh = (rel) => {
  if (!existsSync(join(root, rel))) return;
  const inside = [];
  put(rel, readFileSync(join(root, rel), 'utf8').replace(/<svg\b[^>]*>((?:(?!<\/?svg\b).)*)|<\/svg>/gs, (all, body) => {
    if (body === undefined) { inside.pop(); return all; }
    const tag = all.slice(0, all.length - body.length);
    inside.push(/class="fi9/.test(tag));
    if (inside.includes(true) || !tag.includes('viewBox="0 0 24 24"')) return all;
    const drawn = known.get(body.trim().replace(/>\s+</g, '><'));
    if (!drawn) return all;
    const stroke = Number(/stroke-width="([\d.]+)"/.exec(tag)?.[1] ?? 1.5);
    const markup = drawn[stroke >= 2 ? 1 : 0];
    const line = /^\s*\n/.test(body) ? body.match(/^\s*/)[0] : '';
    return tag + line + markup.replaceAll('/><', `/>${line}<`) + body.match(/\s*$/)[0];
  }));
};
for (const comp of readdirSync(join(root, 'components')).filter((c) => !shown.has(c)))
  for (const file of ['preview.html', 'snippet.html']) refresh(`components/${comp}/${file}`);
// The emblem on a folder or place is a glyph too.
for (const dir of ['folders/light', 'folders/dark', 'places/light', 'places/dark'])
  for (const file of readdirSync(join(root, 'icons', dir))) refresh(`icons/${dir}/${file}`);

// Showcase components: the grid of 24 px tiles and the 16 px strip.
for (const [group, [comp, title]] of Object.entries(GROUPS)) {
  const rel = `components/${comp}/preview.html`;
  const entries = Object.entries(groups[group]);
  const n = entries.length;
  const grid = entries.map(([name, v]) => `<figure class="g9-t">${inline(masters(v)[0], 24)}<figcaption>${name}</figcaption></figure>`).join('');
  const strip = entries.map(([, v]) => inline(masters(v)[1], 16)).join('');
  const before = readFileSync(join(root, rel), 'utf8');
  const grew = !before.includes(`subtitle="${title}: ${n} glyphs"`);
  let html = before
    .replace(/(<div class="g9-g">).*?(<\/div><\/div><\/div><div class="spc">)/s, `$1${grid}$2`)
    .replace(/(<div class="g9-strip">).*?(<\/div><\/div><\/div><\/div>)/s, `$1${strip}$2`)
    .replace(/subtitle="[^"]*"/, `subtitle="${title}: ${n} glyphs"`)
    .replace(/(<p class="ch9-s">)[^<]*/, `$1${title}: ${n} glyphs`)
    .replace(/(<span class="cap"><b>01<\/b>)\d+ glyphs/, `$1${n} glyphs`)
    // The card height is a hint for the showcase; only move it when the count changes.
    .replace(/height=\d+/, (h) => (grew ? `height=${366 + Math.ceil(n / 13) * 84 + Math.ceil(n / 40) * 36}` : h));
  put(rel, html);
}

// Browser page: keep its order, append names it does not list yet.
{
  const rel = 'icons/index.html';
  let html = readFileSync(join(root, rel), 'utf8');
  for (const [group, [, title]] of Object.entries(GROUPS)) {
    const re = new RegExp(`(<section id="g-${group}"><h2>)[^<]*<small>\\d+</small>(</h2><div class="g">)(.*?)(</div></section>)`, 's');
    html = html.replace(re, (all, a, b, figs, end) => {
      for (const name of Object.keys(groups[group])) {
        if (!figs.includes(`data-n="${name}"`))
          figs += `<figure data-n="${name}"><img loading="lazy" data-src="glyphs/THEME/${group}/${name}.svg" alt=""><figcaption>${name}</figcaption></figure>`;
      }
      return `${a}${title} <small>${Object.keys(groups[group]).length}</small>${b}${figs}${end}`;
    });
  }
  // Masters only: a name with a -16 or -32 size counts once.
  const countMasters = (dir) => readdirSync(join(root, 'icons', dir)).filter((f) => f.endsWith('.svg') && !/-(16|32)\.svg$/.test(f)).length;
  let files = 0;
  for (const fam of readdirSync(join(root, 'icons/files/light'))) files += countMasters(`files/light/${fam}`);
  const others = countMasters('folders/light') + countMasters('places/light') + countMasters('apps/light');
  const all = total + files + others;
  html = html.replace(/<small style="color:var\(--mute\)">\d+ icons/, `<small style="color:var(--mute)">${all} icons`);
  put(rel, html);
  const readme = readFileSync(join(root, 'icons/README.md'), 'utf8')
    .replace(/^\d+ icons, each/m, `${all} icons, each`)
    .replace(/\| \d+ glyphs in 16 categories/, `| ${total} glyphs in 16 categories`);
  put('icons/README.md', readme);
  put('README.md', readFileSync(join(root, 'README.md'), 'utf8').replace(/(\| `icons\/` \| )\d+ icons/, `$1${all} icons`));
  for (const rel of ['docs/DESIGN.md', 'docs/OVERVIEW.md'])
    put(rel, readFileSync(join(root, rel), 'utf8').replace(/(\*\*Glyphs\*\*: )\d+ glyphs/, `$1${total} glyphs`));
}
{
  const rel = 'components/GlyphRules/preview.html';
  put(rel, readFileSync(join(root, rel), 'utf8').replace(/How the \d+ glyphs are drawn/g, `How the ${total} glyphs are drawn`));
}

if (check && stale.length) {
  console.error(`glyphs: ${stale.length} files out of date with icons/src/glyphs (first: ${stale[0]}). Run node scripts/icons/build-glyphs.mjs`);
  process.exit(1);
}
console.log(`glyphs: ${total} glyphs in ${Object.keys(GROUPS).length} groups${check ? ' up to date' : ''}`);
