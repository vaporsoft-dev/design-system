// Writes icons/manifest.json: every icon once, with its set, group, sizes
// and the file for each theme. The Icon library page in Storybook reads it,
// and code can use it to look icons up by name.
import { readdirSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const FAMILIES = {
  code: 'Code', bin: 'Executables', data: 'Data', doc: 'Documents', img: 'Images',
  med: 'Media', arc: 'Archives', sys: 'System', sec: 'Security',
};
const nice = (s) => s.replace(/-and-/g, ' and ').replace(/-/g, ' ').replace(/^./, (c) => c.toUpperCase());
const svgs = (dir) => (existsSync(dir) ? readdirSync(dir).filter((f) => f.endsWith('.svg')).sort() : []);

// Group "name.svg", "name-32.svg", "name-16.svg" into one icon with sizes.
function collect(dir, base) {
  const byName = new Map();
  for (const f of svgs(dir)) {
    const m = f.match(/^(.*?)(?:-(16|32))?\.svg$/);
    const name = m[1];
    const size = m[2] ? Number(m[2]) : base;
    if (!byName.has(name)) byName.set(name, []);
    byName.get(name).push(size);
  }
  return [...byName].map(([name, sizes]) => ({ name, sizes: sizes.sort((a, b) => b - a) }));
}

export function writeIconManifest(root) {
  const icons = join(root, 'icons');
  const list = [];
  for (const group of readdirSync(join(icons, 'glyphs/light')).sort()) {
    for (const { name, sizes } of collect(join(icons, 'glyphs/light', group), 24)) {
      list.push({ set: 'Glyphs', group: nice(group), name, sizes,
        path: `glyphs/{theme}/${group}/${name}{size}.svg`, code: `glyphs/current/${group}/${name}{size}.svg` });
    }
  }
  for (const [fam, label] of Object.entries(FAMILIES)) {
    for (const { name, sizes } of collect(join(icons, 'files/light', fam), 64)) {
      list.push({ set: 'File icons', group: label, name: `.${name}`, sizes,
        path: `files/{theme}/${fam}/${name}{size}.svg` });
    }
  }
  for (const [set, dir, base] of [['Folders', 'folders', 64], ['Places', 'places', 64], ['Apps', 'apps', 64]]) {
    for (const { name, sizes } of collect(join(icons, dir, 'light'), base)) {
      list.push({ set, group: set, name, sizes, path: `${dir}/{theme}/${name}{size}.svg` });
    }
  }
  // Sizes go in the path as "" for the master size and "-16" or "-32" otherwise.
  const json = { about: 'Vaporsoft icons. Replace {theme} with light or dark and {size} with "" for the first (master) size or "-<size>" for the others. Glyph code paths use currentColor.', icons: list };
  writeFileSync(join(icons, 'manifest.json'), JSON.stringify(json) + '\n');
  return list.length;
}
