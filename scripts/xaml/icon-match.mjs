// Finds the icon-set entry that an inline <svg> in a snippet draws, so the
// XAML can use the generated template instead of redrawing it.

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseSvg, flatten, toXamlPath, fmt } from './svg.mjs';
import { textLayout } from './text.mjs';
import { px } from './css.mjs';
import { brushKey } from './resources.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '../..');
const manifest = JSON.parse(fs.readFileSync(path.join(repo, 'icons/manifest.json'), 'utf8'));
const layoutText = textLayout(JSON.parse(fs.readFileSync(path.join(here, 'text-outlines.json'), 'utf8')));
const PREFIX = { Glyphs: 'Vs.Glyph', 'File icons': 'Vs.File', Folders: 'Vs.Folder', Places: 'Vs.Place', Apps: 'Vs.App' };

// Geometry and stroke of every shape, ignoring colour: the same drawing in
// any colour or size matches.
const signature = (src) =>
  flatten(parseSvg(src), { text: layoutText, lenient: true }).items
    .map((it) => `${toXamlPath(it.segs)}|${it.stroke ? fmt(it.strokeWidth) : '-'}|${it.fill ? 'f' : '-'}`)
    .join(';');

let index;
function buildIndex() {
  index = new Map();
  for (const icon of manifest.icons) {
    for (const size of icon.sizes) {
      const suffix = size === icon.sizes[0] ? '' : `-${size}`;
      const rel = (icon.code || icon.path.replace('{theme}', 'light')).replace('{size}', suffix);
      const key = `${PREFIX[icon.set]}.${icon.name.replace(/^\./, '')}${suffix}`;
      const sig = signature(fs.readFileSync(path.join(repo, 'icons', rel), 'utf8'));
      if (!index.has(sig)) index.set(sig, { key, glyph: icon.set === 'Glyphs', size });
    }
  }
}

/** Inline SVG source + its computed style -> a ContentControl node, or null. */
export function findIcon(source, cs) {
  if (!index) buildIndex();
  let hit;
  try {
    hit = index.get(signature(source));
  } catch {
    return null;
  }
  if (!hit) return null;
  const attr = (n) => new RegExp(`\\s${n}="([^"]*)"`).exec(source.slice(0, source.indexOf('>')))?.[1];
  const w = px(cs.get('width')) ?? px(attr('width')) ?? hit.size;
  const h = px(cs.get('height')) ?? px(attr('height')) ?? w;
  // Colour icons come in light and dark sets, so they follow the theme.
  const a = { Template: hit.glyph ? { static: hit.key } : { res: hit.key }, Width: fmt(w), Height: fmt(h) };
  if (hit.glyph) {
    const fg = brushKey(cs.light.color, cs.dark.color, 'Icon');
    if (fg) a.Foreground = { res: fg };
  }
  a.Focusable = 'False';
  return { t: 'ContentControl', a, c: [] };
}
