// Builds the stylesheets from css/src/*.css (in name order):
//   css/vaporsoft.css       the full stylesheet, as written
//   css/vaporsoft.min.css   the same rules, minified
//   css/parts/core.min.css  what every page needs: base, shared classes, motion
//   css/parts/<name>.min.css  one file per component with a snippet and rules of its own
//   css/parts/index.json    each part's file and the parts it needs
// A part holds every rule whose subject is one of its component's classes,
// in source order, so core + the parts a page uses style it exactly as the
// full file does. Load core first, then parts in index order.
import { readFileSync, writeFileSync, readdirSync, existsSync, mkdirSync, rmSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import postcss from 'postcss';
import { transformSync } from 'esbuild';
import { variants } from './variants.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const HEADER = '/* Vaporsoft design system. Built from css/src by scripts/build-css.mjs. Load after tokens.css. */\n';
const minify = (css) => transformSync(css, { loader: 'css', minify: true, legalComments: 'none' }).code;

export function buildCss({ order = null } = {}) {
  const srcDir = join(root, 'css/src');
  const parts = readdirSync(srcDir).filter((f) => f.endsWith('.css')).sort();
  const full = HEADER + parts.map((f) => `/* ===== ${f} ===== */\n` + readFileSync(join(srcDir, f), 'utf8')).join('\n');
  writeFileSync(join(root, 'css/vaporsoft.css'), full);
  writeFileSync(join(root, 'css/vaporsoft.min.css'), minify(full));
  return order ? split(full, order) : null;
}

// ---- Who owns a class ----------------------------------------------------
const classesOf = (html) => [...html.matchAll(/\sclass="([^"]*)"/g)].flatMap((m) => m[1].split(/\s+/).filter(Boolean));
const rootClassesOf = (html) => {
  // Classes on the snippet's top-level elements.
  const out = [];
  let depth = 0;
  for (const m of html.matchAll(/<(\/?)([a-zA-Z][\w-]*)([^>]*?)(\/?)>/g)) {
    const [, close, tag, attrs, self] = m;
    const voidTag = /^(area|base|br|col|embed|hr|img|input|link|meta|source|track|wbr)$/i.test(tag) || self;
    if (close) { depth--; continue; }
    if (depth === 0) { const c = attrs.match(/\sclass="([^"]*)"/); if (c) out.push(...c[1].split(/\s+/).filter(Boolean)); }
    if (!voidTag) depth++;
  }
  return out;
};
const kebab = (n) => n.replace(/([a-z0-9])([A-Z])/g, '$1-$2').replace(/([A-Z])([A-Z][a-z])/g, '$1-$2').toLowerCase();

function owners(order) {
  const comps = order.filter((n) => existsSync(join(root, 'components', n, 'snippet.html')));
  const snip = Object.fromEntries(comps.map((n) => [n, readFileSync(join(root, 'components', n, 'snippet.html'), 'utf8')]));
  const readme = Object.fromEntries(comps.map((n) => {
    const f = join(root, 'components', n, 'README.md');
    return [n, existsSync(f) ? readFileSync(f, 'utf8') : ''];
  }));
  const used = {}; // class -> components whose snippet uses it
  for (const n of comps) for (const c of new Set(classesOf(snip[n]))) (used[c] ||= []).push(n);
  // 0. Classes many components start with, named here so they are where people look for them.
  const own = { i: 'core', dot: 'core', ib2: 'core', btn: 'Button', d: 'Button', dq: 'Button', iw: 'TextField', xb: 'TextField' };
  // 1. A class on a snippet's top-level element belongs to that component.
  for (const n of comps) for (const c of rootClassesOf(snip[n])) own[c] ||= n;
  for (const [c, users] of Object.entries(used)) {
    if (own[c]) continue;
    // 2. Named in the README of a component whose snippet uses it.
    const named = users.find((n) => new RegExp(`\\.${c.replace(/[-]/g, '\\-')}(?![\\w-])`).test(readme[n]));
    // 3. Used by three or more components: shared, so core.
    own[c] = named || (users.length >= 3 ? 'core' : users[0]);
  }
  // 4. Not in a snippet, but its README tells people to use it: a layout or a variant.
  for (const n of comps) {
    const rows = [...readme[n].matchAll(/^\| `([\w-]+)` \|/gm)].map((m) => m[1]);
    for (const c of [...rows, ...[...readme[n].matchAll(/`\.([\w-]+)`/g)].map((m) => m[1])]) own[c] ||= n;
  }
  // 5. Inside an instance in the preview: a variant or a state people can see.
  for (const n of comps) {
    const f = join(root, 'components', n, 'preview.html');
    if (existsSync(f)) for (const c of variants(snip[n], readFileSync(f, 'utf8')).inside) own[c] ||= n;
  }
  return { comps, snip, own };
}

// ---- Which part a rule belongs to ----------------------------------------
// A selector's subject is its last compound. The rule goes to the owner of
// the first owned class, reading compounds from the subject leftwards. A shared
// class inside a component (.dtb .i) belongs to that component, not to core.
// Selectors with no class at all (elements, :root) are core. Selectors whose
// classes no snippet uses are showcase-only and stay in the full file.
function bucketOf(selector, own) {
  const compounds = selector.replace(/\([^)]*\)/g, (m) => m.replace(/[\s>+~]/g, '')).split(/\s*[\s>+~]\s*/).filter(Boolean).reverse();
  let anyClass = false, shared = false;
  for (const comp of compounds) {
    for (const [, c] of comp.matchAll(/\.(-?[_a-zA-Z][\w-]*)/g)) {
      anyClass = true;
      if (c.startsWith('mo-')) return 'core'; // mo- motion utilities (enter, leave, page) go on any element, so every page gets them
      if (own[c] === 'core') shared = true;
      else if (own[c]) return own[c];
    }
  }
  return anyClass && !shared ? null : 'core';
}

function split(full, order) {
  const { comps, snip, own } = owners(order);
  const ast = postcss.parse(full);
  const buckets = new Map([['core', []]]);
  for (const n of comps) buckets.set(n, []);
  const push = (b, node, parents) => buckets.get(b).push({ node, parents });

  const walk = (container, parents) => {
    container.each((node) => {
      if (node.type === 'comment') return;
      if (node.type === 'atrule') {
        if (node.name === 'media' || node.name === 'supports' || node.name === 'layer' || node.name === 'container') walk(node, [...parents, node]);
        else push('core', node, parents); // @import, @keyframes, @font-face, @property
        return;
      }
      if (node.type !== 'rule') return;
      const groups = new Map();
      for (const sel of node.selectors) {
        const b = bucketOf(sel, own);
        if (!b) continue;
        if (!groups.has(b)) groups.set(b, []);
        groups.get(b).push(sel);
      }
      for (const [b, sels] of groups) push(b, node.clone({ selectors: sels }), parents);
    });
  };
  walk(ast, []);

  // Serialise a bucket, rebuilding @media wrappers and keeping order.
  // Parts sit one folder deeper, so their font links do too.
  const emit = (items) => {
    const out = postcss.root();
    let open = [], openNodes = [];
    for (const { node, parents } of items) {
      let k = 0;
      while (k < open.length && k < parents.length && open[k] === parents[k]) k++;
      open = open.slice(0, k); openNodes = openNodes.slice(0, k);
      for (let i = k; i < parents.length; i++) {
        const w = parents[i].clone({ nodes: [] });
        (openNodes[i - 1] || out).append(w);
        open.push(parents[i]); openNodes.push(w);
      }
      (openNodes[openNodes.length - 1] || out).append(node.type === 'rule' ? node : node.clone());
    }
    return out.toString().replaceAll('url("../fonts/', 'url("../../fonts/');
  };

  const dir = join(root, 'css/parts');
  rmSync(dir, { recursive: true, force: true });
  mkdirSync(dir, { recursive: true });
  const index = { load: 'Load core.min.css first, then the parts a page uses and the parts those need, in the order listed here. A part without a file needs only core.min.css.', core: 'core.min.css', parts: {} };
  const sizes = {};
  writeFileSync(join(dir, 'core.min.css'), (sizes.core = minify(emit(buckets.get('core')))));
  for (const n of comps) {
    const rules = buckets.get(n);
    const needs = [...new Set(classesOf(snip[n]).map((c) => own[c]).filter((o) => o && o !== 'core' && o !== n))]
      .sort((a, b) => comps.indexOf(a) - comps.indexOf(b));
    // A component that core styles in full has no file of its own.
    const file = rules.length ? `${kebab(n)}.min.css` : null;
    sizes[n] = file ? minify(emit(rules)) : '';
    if (file) writeFileSync(join(dir, file), sizes[n]);
    index.parts[n] = { file, needs };
  }
  writeFileSync(join(dir, 'index.json'), JSON.stringify(index, null, 1) + '\n');
  return { own, sizes, comps };
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const ix = JSON.parse(readFileSync(join(root, 'components/index.json'), 'utf8'));
  const r = buildCss({ order: ix.components.map((c) => c.name) });
  const kb = (s) => (Buffer.byteLength(s) / 1024).toFixed(1);
  console.log(`CSS: full ${kb(readFileSync(join(root, 'css/vaporsoft.css'), 'utf8'))} KB, min ${kb(readFileSync(join(root, 'css/vaporsoft.min.css'), 'utf8'))} KB, core ${kb(r.sizes.core)} KB, ${r.comps.length} parts.`);
}
