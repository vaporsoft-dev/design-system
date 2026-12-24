#!/usr/bin/env node
// Checks pages made with the Vaporsoft design system and says what to change:
//   npx vaporsoft-check src            every .html, .axaml, .xaml and .cs file below a folder
//   npx vaporsoft-check page.html --css    the stylesheets the page needs, as <link> lines
// It finds icons and classes that do not exist, stylesheets that are not loaded,
// and fonts, sizes, colours and corners that are set by hand.
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join, dirname, extname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const home = join(dirname(fileURLToPath(import.meta.url)), '..');
const read = (f) => readFileSync(join(home, f), 'utf8');
const css = JSON.parse(read('css/parts/index.json'));
const classesIn = (text) => new Set([...text.matchAll(/\.(-?[_a-zA-Z][\w-]*)/g)].map((m) => m[1]));
const system = classesIn(read('css/vaporsoft.css'));
// Read when first needed: scripts/agent-index.mjs uses partsFor() to write this index.
let loadedIndex;
const index = () => (loadedIndex ||= JSON.parse(read('agent/index.json')));
const xamlClasses = () => new Set(index().avalonia.flatMap((c) => Object.keys(c.classes || {})));

function distance(a, b) {
  let row = [...Array(b.length + 1).keys()];
  for (let i = 1; i <= a.length; i++) {
    const next = [i];
    for (let k = 1; k <= b.length; k++) next[k] = Math.min(next[k - 1] + 1, row[k] + 1, row[k - 1] + (a[i - 1] !== b[k - 1]));
    row = next;
  }
  return row[b.length];
}
const icons = () => Object.keys(index().icons);
function closest(name) {
  const near = icons().reduce((best, n) => (distance(name, n) < distance(name, best) ? n : best));
  if (distance(name, near) <= 2 && name.length > 4) return near;
  return icons().find((n) => index().icons[n].split(', ').includes(name)) || near;
}

// What a part styles: the classes each of its selectors asks for.
const inParts = classesIn(Object.values(css.parts).map((p) => p.file).concat('core.min.css').filter(Boolean).map((f) => read(`css/parts/${f}`)).join('\n'));
const selectors = Object.values(css.parts).filter((p) => p.file).map(({ file }) => [file, [...read(`css/parts/${file}`).matchAll(/([^{}]+)\{/g)]
  .filter(([, s]) => !s.startsWith('@')).flatMap(([, s]) => s.replace(/:not\([^)]*\)/g, '').split(/,(?![^(]*\))/)).map((s) => [...classesIn(s)]).filter((c) => c.length)]);

/** The files a page with these classes needs besides core.min.css, in the order to load them. */
export const partsFor = (used) => selectors.filter(([, all]) => all.some((classes) => classes.every((c) => used.has(c)))).map(([file]) => file);

// What js/vaporsoft.js adds to a component while it runs.
const BY_SCRIPT = { drop: ['upl', 'upr', 'ft2', 'fi9', 'pg', 'ib2', 'btn', 'sm'], fpk: ['loom-ld'], srch: ['xb', 'i'] };

export const usedClasses = (html) => new Set([...html.matchAll(/\sclass="([^"]*)"/g)].flatMap((m) => m[1].split(/\s+/).filter(Boolean)).flatMap((c) => [c, ...(BY_SCRIPT[c] || [])]));

/** The names an app gives icons of its own: Icons.Add("dice", …). */
export const ownIcons = (text) => [...text.matchAll(/\bIcons\.Add\(\s*"([^"]+)"/g)].map((m) => m[1]);

/** [[line, message]] for the text of one file. own: the names of the app's own icons. */
export function check(file, text, own = []) {
  const found = [];
  const say = (at, message) => found.push([text.slice(0, at).split('\n').length, message]);
  const icon = (at, name) => { if (!icons().includes(name) && !own.includes(name)) say(at, `there is no icon "${name}"; the closest is "${closest(name)}"`); };
  text = text.replace(/<!--[\s\S]*?-->/g, (c) => c.replace(/[^\n]/g, ' '));

  if (extname(file) === '.html') {
    for (const m of text.matchAll(/glyphs\.svg#([\w-]+)/g)) icon(m.index, m[1].replace(/-16$/, ''));
    // Classes: defined by the page itself, by a stylesheet of its own, or by the system.
    const own = classesIn([...text.matchAll(/<style[^>]*>([\s\S]*?)<\/style>/g)].map((m) => m[1]).join('\n'));
    const loaded = new Set();
    let whole = false;
    for (const [, href] of text.matchAll(/<link[^>]*href="([^"]+\.css)"/g)) {
      if (/vaporsoft(\.min)?\.css$/.test(href)) whole = true;
      const part = href.match(/css\/parts\/([\w-]+\.min\.css)$/);
      if (part) loaded.add(part[1]);
      else if (!/^https?:/.test(href) && existsSync(resolve(dirname(file), href))) classesIn(readFileSync(resolve(dirname(file), href), 'utf8')).forEach((c) => own.add(c));
    }
    for (const m of text.matchAll(/\sclass="([^"]*)"/g)) for (const c of m[1].split(/\s+/).filter(Boolean)) {
      if (!own.has(c) && !system.has(c)) say(m.index, `there is no class "${c}"`);
      else if (!own.has(c) && !inParts.has(c) && loaded.size && !whole) say(m.index, `the class "${c}" is only in css/vaporsoft.min.css; load that, or use a class of the index`);
    }
    if (loaded.size && !whole) for (const part of partsFor(usedClasses(text))) if (!loaded.has(part)) say(0, `the page needs css/parts/${part}`);
    for (const m of text.matchAll(/\sstyle="([^"]*)"/g)) {
      const bad = m[1].match(/(?:^|;)\s*(font[\w-]*|(?:background-)?color|border-radius)\s*:\s*(?!var\()/);
      if (bad) say(m.index, `${bad[1]} is set by hand; use a class or a variable`);
    }
  } else if (extname(file) === '.cs') {
    for (const m of text.matchAll(/\b(?:Icon\s*=|icon\s*:|SetLead\([^,"]+,)\s*"([^"]+)"/g)) icon(m.index, m[1]);
  } else {
    for (const m of text.matchAll(/<(?:\w+:)?(Icon)\b[^>]*?\sKind="([^"{]+)"/g)) icon(m.index, m[2]);
    for (const m of text.matchAll(/\s(?:\w+:Icon\.Lead|Icon)="([^"{]+)"/g)) icon(m.index, m[1]);
    if (extname(file) === '.axaml') {
      const known = xamlClasses();
      const own = classesIn([...text.matchAll(/Selector="([^"]*)"/g)].map((m) => m[1]).join(' '));
      for (const m of text.matchAll(/\sClasses="([^"{]*)"/g)) for (const c of m[1].split(/\s+/).filter(Boolean))
        if (!known.has(c) && !own.has(c)) say(m.index, `there is no class "${c}" in the system`);
    }
    for (const m of text.matchAll(/\s(FontSize|FontFamily|CornerRadius)="(?!\{)[^"]*"/g)) say(m.index, `${m[1]} is set by hand; use a class of TextBlock, or leave it to the control`);
    // The colour in a ColorPicker is a value, not a look.
    for (const m of text.replace(/(<vs:ColorPicker[^>]*\sColor=")#[0-9A-Fa-f]+/g, (all, start) => start.padEnd(all.length)).matchAll(/\s(\w+)="#[0-9A-Fa-f]{3,8}"/g)) say(m.index, `${m[1]} has a colour of its own; use {DynamicResource Vs.Brush.…}`);
  }
  return found;
}

function files(path) {
  if (!statSync(path).isDirectory()) return [path];
  return readdirSync(path, { withFileTypes: true }).filter((e) => !/^(node_modules|bin|obj|dist|\..*)$/.test(e.name))
    .flatMap((e) => (e.isDirectory() ? files(join(path, e.name)) : /\.(html|a?xaml|cs)$/.test(e.name) ? [join(path, e.name)] : []));
}

if (process.argv[1] && fileURLToPath(import.meta.url) === resolve(process.argv[1]) || /vaporsoft-check/.test(process.argv[1] || '')) {
  const args = process.argv.slice(2);
  const paths = args.filter((a) => !a.startsWith('--'));
  if (!paths.length) { console.log('Use: vaporsoft-check <files or folders> [--css]'); process.exit(2); }
  const all = paths.flatMap(files);
  if (args.includes('--css')) {
    const used = new Set(all.flatMap((f) => [...usedClasses(readFileSync(f, 'utf8'))]));
    for (const f of ['core.min.css', ...partsFor(used)]) console.log(`<link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/css/parts/${f}">`);
  } else {
    let count = 0;
    const own = all.filter((f) => extname(f) === '.cs').flatMap((f) => ownIcons(readFileSync(f, 'utf8')));
    for (const f of all) for (const [line, message] of check(f, readFileSync(f, 'utf8'), own)) { count++; console.log(`${f}:${line} ${message}`); }
    console.log(count ? `${count} to fix in ${all.length} files.` : `${all.length} files, nothing to fix.`);
    process.exit(count ? 1 : 0);
  }
}
