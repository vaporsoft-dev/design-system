// Draws the centre glyph of every file icon from its source drawing.
//
//   node scripts/icons/build-file-icons.mjs          write the files
//   node scripts/icons/build-file-icons.mjs --check  fail if any file is out of date
//
// Source: icons/src/file-glyphs.json, by family then extension, in display
// order: { "<family>": { "<ext>": { "idea": "<what it shows>", "d": "<inner
// SVG markup on the 24 grid>" } } }. Every type has its own glyph; none is
// shared. Drawn to docs/ICONS.md (24 grid, square caps, mitred joins, 2 px
// gaps, square dots); fills use currentColor, which takes the family colour.
//
// Only the glyph inside the sheet changes. The sheet, fold, family colours and
// the 16 px master (which has no glyph) are left exactly as they are. The label
// is text in a page, which has the font, and an outline in the icon files,
// which must not depend on one. Rewrites:
//   icons/files/{light,dark}/<family>/<ext>.svg and <ext>-32.svg
//   every components/*/preview.html and snippet.html that draws a 64 grid
//   file icon inline (FileIcons*, IconRules, DownloadRow, ReleaseCard, ...)
//   components/FileIcons*/README.md: the "Glyphs" table at the end
import { readFileSync, writeFileSync, readdirSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { outlineText } from './outline.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const check = process.argv.includes('--check');
const src = JSON.parse(readFileSync(join(root, 'icons/src/file-glyphs.json'), 'utf8'));
export const FAMILY_COMPONENT = {
  code: 'FileIconsCode', bin: 'FileIconsExecutables', data: 'FileIconsData', doc: 'FileIconsDocuments',
  img: 'FileIconsImages', med: 'FileIconsMedia', arc: 'FileIconsArchives', sys: 'FileIconsSystem', sec: 'FileIconsSecurity',
};

const glyph = new Map();
for (const [fam, types] of Object.entries(src)) {
  if (!FAMILY_COMPONENT[fam]) throw new Error(`unknown family ${fam}`);
  for (const [ext, { d }] of Object.entries(types)) {
    if (glyph.has(ext)) throw new Error(`.${ext} is listed twice`);
    glyph.set(ext, { fam, d });
  }
}
// Every type on disk needs a drawing, and no two drawings may be the same.
const seen = new Map();
for (const fam of Object.keys(FAMILY_COMPONENT)) {
  for (const f of readdirSync(join(root, 'icons/files/light', fam))) {
    const ext = f.replace(/(-16|-32)?\.svg$/, '');
    if (!glyph.has(ext)) throw new Error(`icons/files/*/${fam}/${f} has no glyph in icons/src/file-glyphs.json`);
  }
}
for (const [ext, { d }] of glyph) {
  if (seen.has(d)) throw new Error(`.${ext} and .${seen.get(d)} have the same glyph; every type needs its own`);
  seen.set(d, ext);
}

const stale = [];
function put(rel, text) {
  const file = join(root, rel);
  if (readFileSync(file, 'utf8') === text) return;
  if (check) return stale.push(rel);
  writeFileSync(file, text);
}

// An inline file icon: <svg class="fi9" ...>, its sheet and fold, then the
// nested 24 grid <svg> that holds the glyph. The type comes from the icon's
// aria-label ("PY file") or, where a wrapper carries the label, from the
// extension printed on the sheet.
const ICON = /(<svg class="fi9[^"]*"([^>]*)>\s*(?:<path[^>]*\/>\s*){2}<svg [^>]*viewBox="0 0 24 24"[^>]*>)([\s\S]*?)(\s*<\/svg>)(\s*<text[^>]*>([A-Z0-9]+)<\/text>)?/g;
const byLabel = new Map();
for (const [ext, { fam }] of glyph) {
  const label = readFileSync(join(root, `icons/files/light/${fam}/${ext}.svg`), 'utf8').match(/aria-label="([A-Z0-9]+) file"/)[1];
  byLabel.set(label, ext);
}
// Snippets put each element on its own line; their nested <svg> takes the
// family colour through a color attribute when the glyph has a fill.
const pretty = (d, indent) => d.split(/(?<=\/>)/).map((el) => `\n${indent}${el}`).join('');
function refresh(html) {
  return html.replace(ICON, (all, open, attrs, inner, close, text = '', label) => {
    const named = attrs.match(/aria-label="([A-Z0-9]+) file"/)?.[1];
    const g = glyph.get(named ? named.toLowerCase() : byLabel.get(label));
    if (!g) return all;
    // A glyph with a fill paints it in currentColor: give the nested <svg> the family colour.
    let tag = open;
    const nested = tag.slice(tag.lastIndexOf('<svg'));
    if (g.d.includes('currentColor') && !/\scolor=|color:/.test(nested)) {
      tag = tag.replace(/>$/, ` color="${nested.match(/\sstroke="([^"]*)"/)[1]}">`);
    }
    if (!/\n/.test(inner)) return tag + g.d + close + text;
    const indent = (inner.match(/\n([ \t]*)</) || [, '    '])[1];
    return tag + pretty(g.d, indent) + close + text;
  });
}

// The icon files themselves.
for (const [ext, { fam, d }] of glyph) {
  for (const theme of ['light', 'dark']) {
    for (const size of ['', '-32']) {
      const rel = `icons/files/${theme}/${fam}/${ext}${size}.svg`;
      const text = readFileSync(join(root, rel), 'utf8');
      const next = outlineText(text).replace(/(<svg x="[^"]*" y="[^"]*" width="[^"]*" height="[^"]*" viewBox="0 0 24 24"[^>]*>)[\s\S]*?(<\/svg>)/, `$1${d}$2`);
      if (next === text && !text.includes(d)) throw new Error(`${rel}: no glyph found to replace`);
      put(rel, next);
    }
  }
}

// Every component that draws a file icon inline.
for (const comp of readdirSync(join(root, 'components'))) {
  for (const file of ['preview.html', 'snippet.html']) {
    const rel = `components/${comp}/${file}`;
    if (!existsSync(join(root, rel))) continue;
    const html = readFileSync(join(root, rel), 'utf8');
    if (!html.includes('class="fi9')) continue;
    put(rel, refresh(html));
  }
}

// Each family's notes end with a table of its glyphs.
for (const [fam, comp] of Object.entries(FAMILY_COMPONENT)) {
  const rel = `components/${comp}/README.md`;
  const md = readFileSync(join(root, rel), 'utf8').replace(/\n## Glyphs\n[\s\S]*$/, '').trimEnd();
  const rows = Object.entries(src[fam]).map(([ext, { idea }]) => `| \`.${ext}\` | ${idea} |`).join('\n');
  put(rel, `${md}\n\n## Glyphs\n\nEvery type has its own glyph, drawn to the glyph rules and kept in \`icons/src/file-glyphs.json\` (build: \`node scripts/icons/build-file-icons.mjs\`).\n\n| Type | Glyph |\n| --- | --- |\n${rows}\n`);
}

if (check && stale.length) {
  console.error(`file icons: ${stale.length} files out of date with icons/src/file-glyphs.json (first: ${stale[0]}). Run node scripts/icons/build-file-icons.mjs`);
  process.exit(1);
}
console.log(`file icons: ${glyph.size} types, ${seen.size} distinct glyphs${check ? ', up to date' : ''}`);
