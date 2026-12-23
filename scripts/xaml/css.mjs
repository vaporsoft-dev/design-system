// Reads css/vaporsoft.css and answers "what does this element end up with?"
// for the simple selectors the component themes need: one element, its
// classes and attributes, a state (hover, pressed, focus, disabled) and a
// theme. The XAML themes take their sizes, colours and fonts from here, so
// a change to the CSS reaches the XAML on the next build.

import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const postcss = createRequire(path.join(repo, 'package.json'))('postcss');

// State classes and pseudo-classes the CSS uses for the same state.
const STATES = {
  hover: { pseudo: ['hover'], cls: ['is-hover'] },
  pressed: { pseudo: ['active'], cls: ['is-active'] },
  focus: { pseudo: ['focus-visible', 'focus'], cls: ['is-focus'] },
  disabled: { pseudo: ['disabled'], cls: ['dis'], attrs: { disabled: '', 'aria-disabled': 'true' } },
};

// ---------- selector parsing ----------

function splitTop(s, sep) {
  const out = [];
  let depth = 0, cur = '';
  for (const ch of s) {
    if (ch === '(' || ch === '[') depth++;
    if (ch === ')' || ch === ']') depth--;
    if (depth === 0 && sep.test(ch)) { out.push(cur); cur = ''; continue; }
    cur += ch;
  }
  out.push(cur);
  return out;
}

// "a.b[c=d]:hover:not(.e)" -> { tag, cls, attrs, pseudo, not }
function parseCompound(s) {
  const c = { tag: null, cls: [], attrs: [], pseudo: [], not: [], el: null };
  const re = /^([a-zA-Z][\w-]*|\*)|\.([\w-]+)|\[([\w-]+)(?:([~|^$*]?=)"?([^\]"]*)"?)?\]|::([\w-]+)|:not\(([^)]*)\)|:([\w-]+)(\([^)]*\))?/g;
  let m, used = 0;
  while ((m = re.exec(s))) {
    if (m.index !== used) return null;
    used = re.lastIndex;
    if (m[1]) c.tag = m[1] === '*' ? null : m[1].toLowerCase();
    else if (m[2]) c.cls.push(m[2]);
    else if (m[3]) c.attrs.push({ name: m[3], op: m[4] || null, value: m[5] ?? null });
    else if (m[6]) c.el = m[6];
    else if (m[7] !== undefined) c.not.push(...m[7].split(',').map((x) => parseCompound(x.trim())));
    else if (m[8]) c.pseudo.push(m[8] + (m[9] || ''));
  }
  return used === s.length ? c : null;
}

// Returns { target, ancestors } where ancestors run from the nearest to the
// furthest, each with how it relates to the compound below it (' ' or '>').
// The general sibling combinator (~) is not supported: those rules are skipped.
// Splits at combinators and spaces outside parentheses (a :has() keeps its own).
function selectorParts(sel) {
  const out = [];
  let depth = 0, cur = '';
  const flush = () => { if (cur) out.push(cur); cur = ''; };
  for (const ch of sel.trim()) {
    if (ch === '(' || ch === '[') depth++;
    if (ch === ')' || ch === ']') depth--;
    if (depth === 0 && /\s/.test(ch)) { flush(); continue; }
    if (depth === 0 && /[>+~]/.test(ch)) { flush(); out.push(ch); continue; }
    cur += ch;
  }
  flush();
  return out;
}

function parseSelector(sel) {
  const parts = selectorParts(sel);
  if (parts.some((p) => p === '~')) return null;
  const chain = []; // left to right: { compound, comb } where comb links it to its left neighbour
  let comb = ' ';
  for (const p of parts) {
    if (p === '>' || p === '+') { comb = p; continue; }
    const c = parseCompound(p);
    if (!c) return null;
    chain.push({ compound: c, comb });
    comb = ' ';
  }
  const ancestors = [];
  for (let i = chain.length - 2; i >= 0; i--) ancestors.push({ compound: chain[i].compound, rel: chain[i + 1].comb });
  // ancestors[i].rel: how ancestors[i] relates to the compound before it: ' ' ancestor, '>' parent, '+' previous sibling
  return { target: chain.at(-1).compound, ancestors };
}

const specificity = ({ target, ancestors }) =>
  [target, ...ancestors.map((a) => a.compound)].reduce(
    (s, c) => {
      s[1] += c.cls.length + c.attrs.length + c.pseudo.length;
      s[2] += (c.tag ? 1 : 0) + (c.el ? 1 : 0);
      for (const n of c.not) if (n) { s[1] += n.cls.length + n.attrs.length + n.pseudo.length; s[2] += n.tag ? 1 : 0; }
      return s;
    },
    [0, 0, 0],
  );

// ---------- matching ----------

function matches(c, el) {
  if (!c || (c.el || null) !== (el.el || null)) return false;
  if (c.tag && c.tag !== el.tag) return false;
  if (!c.cls.every((k) => el.cls.has(k))) return false;
  for (const a of c.attrs) {
    if (!(a.name in el.attrs)) return false;
    const v = el.attrs[a.name];
    if (a.op === '=' && v !== a.value) return false;
    if (a.op === '~=' && !v.split(/\s+/).includes(a.value)) return false;
  }
  for (const p of c.pseudo) {
    if (p === 'first-child') { if (el.index !== 0) return false; continue; }
    if (p === 'last-child') { if (el.index == null || el.index !== el.count - 1) return false; continue; }
    if (p === 'only-child') { if (el.count !== 1) return false; continue; }
    if (p === 'first-of-type') { if (el.typeIndex !== 0) return false; continue; }
    if (p === 'last-of-type') { if (el.typeIndex == null || el.typeIndex !== el.typeCount - 1) return false; continue; }
    const has = /^has\((.+)\)$/.exec(p);
    if (has) { if (!el.node || !hasMatch(has[1], el.node)) return false; continue; }
    const nth = /^nth-child\((.+)\)$/.exec(p);
    if (nth) { if (el.index == null || !nthMatch(nth[1], el.index + 1)) return false; continue; }
    if (!el.pseudo.has(p)) return false;
  }
  return !c.not.some((n) => matches(n, el));
}

// :has(> .a, .b > .c): some descendant (or child, with >) of the element's
// markup matches. Needs the element's markup node, which the converter passes.
function hasMatch(arg, node) {
  const kids = (n) => {
    const els = (n.children || []).filter((c) => c.tag && c.tag !== '#text');
    return els.map((c, i) => ({ c, el: { tag: c.tag, cls: new Set((c.attrs?.class || '').split(/\s+/).filter(Boolean)), attrs: c.attrs || {}, pseudo: new Set(), index: i, count: els.length, node: c } }));
  };
  const walk = (n, chain, i, childOnly) => {
    for (const { c, el } of kids(n)) {
      if (matches(chain[i].compound, el) && (i === chain.length - 1 || walk(c, chain, i + 1, chain[i + 1].comb === '>'))) return true;
      if (!childOnly && walk(c, chain, i, false)) return true;
    }
    return false;
  };
  return splitTop(arg, /,/).some((alt) => {
    const parts = selectorParts(alt);
    const chain = [];
    let comb = parts[0] === '>' ? '>' : ' ';
    for (const x of parts[0] === '>' ? parts.slice(1) : parts) {
      if (x === '>' || x === '+' || x === '~') { if (x !== '>') return false; comb = x; continue; }
      const c = parseCompound(x);
      if (!c) return false;
      chain.push({ compound: c, comb });
      comb = ' ';
    }
    return chain.length > 0 && walk(node, chain, 0, chain[0].comb === '>');
  });
}

// :nth-child(an+b), odd, even.
function nthMatch(expr, pos) {
  const e = expr.replace(/\s+/g, '').toLowerCase();
  if (e === 'odd') return pos % 2 === 1;
  if (e === 'even') return pos % 2 === 0;
  const m = /^([+-]?\d*)n([+-]\d+)?$/.exec(e);
  if (!m) return /^[+-]?\d+$/.test(e) && +e === pos;
  const a = m[1] === '' || m[1] === '+' ? 1 : m[1] === '-' ? -1 : +m[1], b = +(m[2] || 0);
  if (a === 0) return pos === b;
  const n = (pos - b) / a;
  return Number.isInteger(n) && n >= 0;
}

// Match the left part of a selector, walking up from the element through
// parents (' ' and '>') and previous siblings ('+'). [data-theme=x] matches
// the theme, as if on <html>.
function chainMatch(ancestors, el) {
  function walk(i, cur) {
    if (i === ancestors.length) return true;
    const { compound, rel } = ancestors[i];
    if (rel === '+') return !!cur.prev && matches(compound, cur.prev) && walk(i + 1, cur.prev);
    if (rel === '>') return !!cur.parent && matches(compound, cur.parent) && walk(i + 1, cur.parent);
    for (let p = cur.parent; p; p = p.parent) if (matches(compound, p) && walk(i + 1, p)) return true;
    return false;
  }
  return walk(0, el);
}

// ---------- loading ----------

let rules;
function load() {
  if (rules) return rules;
  rules = [];
  const root = postcss.parse(fs.readFileSync(path.join(repo, 'css/vaporsoft.css'), 'utf8'));
  let order = 0;
  root.walkRules((rule) => {
    if (rule.parent.type === 'atrule') return; // @media, @supports, @keyframes: screen-specific
    const decls = [];
    rule.each((d) => d.type === 'decl' && decls.push(d));
    for (const sel of splitTop(rule.selector, /,/)) {
      const parsed = parseSelector(sel);
      if (parsed) rules.push({ sel: sel.trim(), ...parsed, spec: specificity(parsed), order: order++, decls });
    }
  });
  return rules;
}

const toEl = (e) => {
  if (typeof e === 'string') {
    const c = parseCompound(e);
    const attrs = {};
    for (const a of c.attrs) attrs[a.name] = a.value ?? '';
    return { tag: c.tag, cls: new Set(c.cls), attrs, pseudo: new Set() };
  }
  return { tag: e.tag, el: e.el, node: e.node, cls: new Set(e.cls || []), attrs: { ...(e.attrs || {}) }, pseudo: new Set(e.pseudo || []), index: e.index, count: e.count, typeIndex: e.typeIndex, typeCount: e.typeCount, prev: e.prev ? toEl(e.prev) : null };
};

// Link a path (root first) into elements with parents, ending at <html data-theme>.
function linkPath(target, theme) {
  const els = [].concat(target).map(toEl);
  let parent = { tag: 'html', cls: new Set(), attrs: { 'data-theme': theme }, pseudo: new Set() };
  for (const e of els) {
    if (e.tag === 'html') { e.attrs['data-theme'] = theme; e.parent = null; parent = e; continue; }
    // A ::before or ::after entry follows its element; its selector chain
    // starts at the element's own parent.
    e.parent = e.el ? parent.parent : parent;
    if (e.prev) e.prev.parent = parent;
    parent = e;
  }
  return els;
}

/**
 * Final declarations for an element.
 *   resolve('button.btn.p', { state: 'hover', theme: 'dark' })
 *   resolve([{ tag: 'div', cls: ['co'] }, { tag: 'b' }])   // path from an ancestor down to the element
 * Returns a plain object of property -> value (var() references kept).
 */
export function resolve(target, { state = null, theme = 'light', attrs = {}, raw = false } = {}) {
  const el = linkPath(target, theme).pop();
  Object.assign(el.attrs, attrs);
  for (const s of [].concat(state || [])) {
    const st = STATES[s];
    if (!st) throw new Error(`unknown state ${s}`);
    st.pseudo.forEach((p) => el.pseudo.add(p));
    st.cls.forEach((k) => el.cls.add(k));
    Object.assign(el.attrs, st.attrs || {});
  }
  const hits = load()
    .filter((r) => matches(r.target, el) && chainMatch(r.ancestors, el))
    .sort((a, b) => a.spec[0] - b.spec[0] || a.spec[1] - b.spec[1] || a.spec[2] - b.spec[2] || a.order - b.order);
  if (raw) {
    // Declarations in cascade order, unexpanded; !important ones last.
    const list = [];
    for (const r of hits) for (const d of r.decls) list.push([d.prop, d.value, d.important]);
    return [...list.filter((d) => !d[2]), ...list.filter((d) => d[2])];
  }
  const out = {};
  const important = new Set();
  for (const r of hits)
    for (const d of r.decls) {
      for (const [prop, value] of expand(d.prop, d.value)) {
        if (important.has(prop) && !d.important) continue;
        out[prop] = value;
        if (d.important) important.add(prop);
      }
    }
  return out;
}

// Shorthands the themes read as longhands.
function expand(prop, value) {
  const sides = (v) => {
    const p = splitTop(v.trim(), /\s/).filter(Boolean);
    const [t, r = t, b = t, l = r] = p;
    return [t, r, b, l];
  };
  if (prop === 'padding' || prop === 'margin') {
    const [t, r, b, l] = sides(value);
    return [[prop, value], [`${prop}-top`, t], [`${prop}-right`, r], [`${prop}-bottom`, b], [`${prop}-left`, l]];
  }
  if (prop === 'border' || /^border-(top|right|bottom|left)$/.test(prop)) {
    const parts = splitTop(value.trim(), /\s/).filter(Boolean);
    const width = parts.find((p) => /^-?[\d.]+(px)?$/.test(p) || p === '0') ?? (value === 'none' || value === '0' ? '0' : null);
    const style = parts.find((p) => /^(solid|dashed|dotted|none|double)$/.test(p));
    const color = parts.find((p) => p !== width && p !== style);
    const out = [[prop, value]];
    const sideList = prop === 'border' ? ['top', 'right', 'bottom', 'left'] : [prop.slice(7)];
    for (const s of sideList) {
      if (width != null) out.push([`border-${s}-width`, width]);
      if (style) out.push([`border-${s}-style`, style]);
      if (color) out.push([`border-${s}-color`, color]);
    }
    if (prop === 'border') {
      if (width != null) out.push(['border-width', width]);
      if (color) out.push(['border-color', color]);
    }
    return out;
  }
  if (prop === 'inset') {
    const [t, r, b, l] = sides(value);
    return [[prop, value], ['top', t], ['right', r], ['bottom', b], ['left', l]];
  }
  if (prop === 'border-style') return [[prop, value], ...['top', 'right', 'bottom', 'left'].map((s, i) => [`border-${s}-style`, sides(value)[i]])];
  if (prop === 'border-color') return [[prop, value], ...['top', 'right', 'bottom', 'left'].map((s, i) => [`border-${s}-color`, sides(value)[i]])];
  if (prop === 'border-width') return [[prop, value], ...['top', 'right', 'bottom', 'left'].map((s, i) => [`border-${s}-width`, sides(value)[i]])];
  if (prop === 'background' && !/url\(|gradient/.test(value)) return [[prop, value], ['background-color', value], ['background-image', 'none']];
  if (prop === 'background') {
    // Layers: <image> [<position> [/ <size>]] [<repeat>], the last one may add a colour.
    const layers = splitTop(value, /,/).map((l) => l.trim());
    const img = [], pos = [], size = [], rep = [];
    let colour = 'transparent';
    layers.forEach((l, i) => {
      const parts = splitTop(l, /\s/).filter(Boolean);
      const fn = parts.findIndex((x) => /gradient\(|url\(/.test(x));
      img.push(fn >= 0 ? parts[fn] : 'none');
      const rest = parts.filter((_, k) => k !== fn);
      const r = rest.filter((x) => /^(no-repeat|repeat|repeat-x|repeat-y|space|round)$/.test(x));
      rep.push(r.join(' ') || 'repeat');
      let geo = rest.filter((x) => !r.includes(x));
      if (i === layers.length - 1) {
        const c = geo.findIndex((x) => /^(#|rgb|hsl|color-mix|transparent|white|black)/i.test(x));
        if (c >= 0) { colour = geo[c]; geo = geo.filter((_, k) => k !== c); }
      }
      const g = geo.join(' ').split('/');
      pos.push(g[0].trim() || '0% 0%');
      size.push((g[1] || '').trim() || 'auto');
    });
    return [[prop, value], ['background-color', colour], ['background-image', img.join(',')], ['background-position', pos.join(',')], ['background-size', size.join(',')], ['background-repeat', rep.join(',')]];
  }
  if (prop === 'font') {
    // [style] [weight] size[/line-height] family
    const m = /^(?:(italic|normal)\s+)?(?:(\d{3}|bold|normal)\s+)?([\d.]+px)(?:\/([\d.]+(?:px)?))?\s+(.+)$/.exec(value.trim());
    if (!m) return [[prop, value]];
    const out = [[prop, value], ['font-size', m[3]], ['font-family', m[5]]];
    if (m[2]) out.push(['font-weight', m[2] === 'bold' ? '700' : m[2] === 'normal' ? '400' : m[2]]);
    if (m[4]) out.push(['line-height', m[4]]);
    return out;
  }
  return [[prop, value]];
}

// Every rule that can touch an element with these classes, for debugging:
// node scripts/xaml/css.mjs .btn.p hover
if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [sel, state, theme] = process.argv.slice(2);
  console.log(resolve(sel, { state: state && state !== '-' ? state.split('+') : null, theme: theme || 'light' }));
}

// ---------- values ----------

let varCache;
// Custom properties per theme, from tokens.css and the :root rules of the CSS.
export function cssVars(theme) {
  varCache ??= {};
  if (varCache[theme]) return varCache[theme];
  const out = {};
  for (const file of ['tokens/tokens.css', 'css/vaporsoft.css']) {
    postcss.parse(fs.readFileSync(path.join(repo, file), 'utf8')).walkRules((rule) => {
      if (rule.parent.type === 'atrule') return;
      for (const sel of splitTop(rule.selector, /,/).map((s) => s.trim())) {
        const isRoot = sel === ':root' || sel === 'html';
        const darkM = /^(?:html|:root)?\[data-theme=["']?(\w+)["']?\]$/.exec(sel);
        if (!isRoot && !(darkM && darkM[1] === theme)) continue;
        rule.walkDecls((d) => {
          if (d.prop.startsWith('--')) out[d.prop] = d.value.trim();
        });
      }
    });
  }
  return (varCache[theme] = out);
}

// Replace var(--x, fallback) with its value, recursively.
export function substitute(value, theme) {
  const vars = cssVars(theme);
  for (let guard = 0; /var\(/.test(value) && guard < 20; guard++) {
    value = value.replace(/var\((--[\w-]+)\s*(?:,\s*([^()]*(?:\([^()]*\)[^()]*)*))?\)/g, (_, name, fb) => vars[name] ?? fb ?? '');
  }
  return value.trim();
}

/** Length in px, or null when it isn't a fixed length. */
export function px(value, theme = 'light') {
  if (value == null) return null;
  const v = substitute(String(value), theme);
  if (v === '0') return 0;
  const m = /^(-?[\d.]+)px$/.exec(v);
  return m ? parseFloat(m[1]) : null;
}

const NAMED = { white: [255, 255, 255, 1], black: [0, 0, 0, 1], transparent: [0, 0, 0, 0] };

/** Colour as [r, g, b, a] (0-255, a 0-1), or null. */
export function color(value, theme = 'light') {
  if (value == null) return null;
  const v = substitute(String(value), theme).toLowerCase();
  if (NAMED[v]) return NAMED[v];
  let m = /^#([0-9a-f]{3,8})$/.exec(v);
  if (m) {
    let h = m[1];
    if (h.length <= 4) h = [...h].map((c) => c + c).join('');
    const n = [0, 2, 4, 6].map((i) => parseInt(h.slice(i, i + 2) || 'ff', 16));
    return [n[0], n[1], n[2], n[3] / 255];
  }
  m = /^rgba?\(([^)]+)\)$/.exec(v);
  if (m) {
    const p = m[1].split(/[\s,/]+/).filter(Boolean).map((x) => (x.endsWith('%') ? parseFloat(x) / 100 : parseFloat(x)));
    return [p[0], p[1], p[2], p[3] ?? 1];
  }
  m = /^color-mix\(in srgb,\s*(.+)\)$/.exec(v);
  if (m) {
    const [a, b] = splitTop(m[1], /,/).map((s) => s.trim());
    const part = (s) => {
      const pm = /^(.*?)\s+([\d.]+)%$/.exec(s);
      return pm ? [pm[1], parseFloat(pm[2]) / 100] : [s, null];
    };
    let [ca, pa] = part(a), [cb, pb] = part(b);
    if (pa == null && pb == null) pa = pb = 0.5;
    else if (pa == null) pa = 1 - pb;
    else if (pb == null) pb = 1 - pa;
    const A = color(ca, theme), B = color(cb, theme);
    if (!A || !B) return null;
    // Premultiplied interpolation, as CSS Color 5 specifies.
    const alpha = A[3] * pa + B[3] * pb;
    if (!alpha) return [0, 0, 0, 0];
    const ch = (i) => (A[i] * A[3] * pa + B[i] * B[3] * pb) / alpha;
    return [ch(0), ch(1), ch(2), alpha];
  }
  return null;
}

/** Apply a CSS filter: brightness(x) to a colour. */
export function filtered(rgba, filter, theme = 'light') {
  if (!rgba || !filter) return rgba;
  const m = /brightness\(([\d.]+)\)/.exec(substitute(filter, theme));
  if (!m) return rgba;
  const k = parseFloat(m[1]);
  return [rgba[0] * k, rgba[1] * k, rgba[2] * k, rgba[3]].map((c, i) => (i < 3 ? Math.min(255, c) : c));
}

/** Rules with ::before or ::after that reach an element with these classes. */
export function pseudoElements(target, theme = 'light') {
  const el = linkPath(target, theme).pop();
  return load().filter(
    (r) => ['before', 'after'].includes(r.target.el) && matches({ ...r.target, el: null, pseudo: r.target.pseudo.filter((p) => /child/.test(p)) }, el) &&
      chainMatch(r.ancestors, el) && r.decls.some((d) => d.prop === 'content' && d.value !== 'none'),
  );
}

let frames;
/** @keyframes by name: [{ at: 0..1, decls: { prop: value } }], the last definition winning, as in CSS. */
export function keyframes(name) {
  if (!frames) {
    frames = {};
    postcss.parse(fs.readFileSync(path.join(repo, 'css/vaporsoft.css'), 'utf8')).walkAtRules('keyframes', (at) => {
      if (at.parent.type !== 'root') return;
      const list = [];
      at.each((rule) => {
        if (rule.type !== 'rule') return;
        const decls = {};
        rule.each((d) => { if (d.type === 'decl') for (const [p, v] of expand(d.prop, d.value)) decls[p] = v; });
        for (const sel of rule.selector.split(',').map((x) => x.trim()))
          list.push({ at: sel === 'from' ? 0 : sel === 'to' ? 1 : parseFloat(sel) / 100, decls });
      });
      frames[at.params.trim()] = list.sort((a, b) => a.at - b.at);
    });
  }
  return frames[name] || null;
}

// The few browser defaults the snippets rely on without restating them.
const UA = {
  b: [['font-weight', '700']],
  strong: [['font-weight', '700']],
  i: [['font-style', 'italic']],
  em: [['font-style', 'italic']],
  pre: [['white-space', 'pre']],
  ul: [['list-style-type', 'disc']],
  ol: [['list-style-type', 'decimal']],
};

const EM_LENGTHS = /^(width|height|(min|max)-(width|height)|(padding|margin)(-(top|right|bottom|left))?|top|right|bottom|left|gap|row-gap|column-gap|border(-(top|right|bottom|left))?-width|text-indent)$/;

// Properties that pass from parent to child in CSS.
const INHERITED = new Set(['color', 'font-family', 'font-size', 'font-weight', 'font-style', 'line-height', 'letter-spacing', 'text-transform', 'text-align', 'white-space', 'visibility', 'cursor', 'list-style-type']);

/**
 * Computed style of the last element of a path, CSS-style: inherited
 * properties and custom properties flow down from the ancestors, and every
 * var() is replaced. Each path entry is { tag, cls, attrs, style } where
 * style is the element's own inline style attribute.
 */
export function computed(pathIn, { theme = 'light', state = null } = {}) {
  const path = [].concat(pathIn);
  let inherited = {};
  const custom = { ...cssVars(theme) };
  let out = {};
  for (let i = 0; i < path.length; i++) {
    // The browser's own defaults come first, so the stylesheet wins.
    const decls = [...(path[i].el ? [] : UA[path[i].tag] || []), ...resolve(path.slice(0, i + 1), { theme, state: i === path.length - 1 ? state : null, raw: true })];
    for (const decl of String(path[i].style || '').split(';')) {
      const k = decl.indexOf(':');
      if (k > 0) decls.push([decl.slice(0, k).trim(), decl.slice(k + 1).trim()]);
    }
    // Custom properties first (they apply to the whole element), then the rest.
    for (const [p, v] of decls) if (p.startsWith('--')) custom[p] = v;
    const sub = (v) => {
      for (let g = 0; /var\(/.test(v) && g < 20; g++)
        v = v.replace(/var\((--[\w-]+)\s*(?:,\s*([^()]*(?:\([^()]*\)[^()]*)*))?\)/g, (_, n, fb) => custom[n] ?? fb ?? '');
      return evalCalc(v.trim());
    };
    out = { ...inherited };
    for (const [p, v] of decls) {
      if (p.startsWith('--')) continue;
      const value = v === 'inherit' ? inherited[p] : sub(v);
      if (value === undefined) continue;
      for (const [lp, lv] of expand(p, value)) out[lp] = lv;
    }
    // currentColor in any other property is this element's own colour.
    for (const [p, v] of Object.entries(out)) if (p !== 'color' && /currentcolor/i.test(v) && out.color) out[p] = v.replace(/currentcolor/gi, out.color);
    // Viewport units at the desktop window (dvh, svh and lvh are vh there).
    for (const [p, v] of Object.entries(out))
      if (EM_LENGTHS.test(p) && /[\d.](d|s|l)?v(w|h|min|max)\b/.test(v)) out[p] = evalCalc(v.replace(/(-?[\d.]+)[dsl]?(vw|vh|vmin|vmax)\b/g, (_, n, u) => `${Math.round(n * VIEWPORT[u] * 1000) / 1000}px`));
    // Lengths in em are the element's own font size, as the browser computes them.
    const fs = /^([\d.]+)px$/.exec(out['font-size'] || '')?.[1] ?? inherited['font-size']?.match(/^([\d.]+)px$/)?.[1] ?? 16;
    for (const [p, v] of Object.entries(out))
      if (EM_LENGTHS.test(p) && /[\d.]em\b/.test(v)) out[p] = v.replace(/(-?[\d.]+)em\b/g, (_, n) => `${Math.round(n * fs * 1000) / 1000}px`);
    inherited = Object.fromEntries(Object.entries(out).filter(([p]) => INHERITED.has(p)));
  }
  return out;
}

// calc() with px lengths and plain numbers: calc(32px*.38) -> 12.16px
/**
 * An inset box-shadow with no blur draws edges inside the box, like a
 * border that takes no room: `inset 0 -2px red` is a 2px bottom edge,
 * `inset 0 0 0 1px red` a ring. Returns { sides: [left, top, right, bottom],
 * color } when every shadow is such an edge in one colour, or null.
 */
export function insetEdges(value) {
  if (!value || value === 'none') return null;
  const sides = [0, 0, 0, 0];
  let colour = null;
  for (const part of value.split(/,(?![^(]*\))/)) {
    const c = /(?:rgba?|color-mix|hsla?)\(.*\)|#[0-9a-f]{3,8}\b|\b[a-z]+$/i.exec(part.replace(/^\s*inset\s+/, ''))?.[0];
    if (!/^\s*inset\b/.test(part) || !c || (colour && colour !== c)) return null;
    colour = c;
    const [x = 0, y = 0, blur = 0, spread = 0] = part.replace(/^\s*inset\s+/, '').replace(c, '').trim().split(/\s+/).map((n) => parseFloat(n) || 0);
    if (blur) return null;
    const grow = (i, n) => { sides[i] = Math.max(sides[i], n); };
    for (let i = 0; i < 4; i++) grow(i, spread);
    if (x > 0) grow(0, x + spread); else if (x < 0) grow(2, -x + spread);
    if (y > 0) grow(1, y + spread); else if (y < 0) grow(3, -y + spread);
  }
  return sides.some(Boolean) ? { sides, color: colour } : null;
}

// Viewport units are read at a desktop window, 1280 by 800, the size the
// native controls are designed for.
const VIEWPORT = { vw: 12.8, vh: 8, vmin: 8, vmax: 12.8 };

export function evalCalc(v) {
  let prev;
  do {
    prev = v;
    v = v.replace(/\b(calc|clamp|min|max)\(([^()]*)\)/g, (m, fn, body) => {
      const args = body.split(',').map((a) => a.trim().replace(/([\d.]+)(vw|vh|vmin|vmax)\b/g, (_, n, u) => `${n * VIEWPORT[u]}px`));
      const unit = args.some((a) => /px/.test(a)) ? 'px' : '';
      const nums = args.map((a) => {
        if (/%|em|fr|var\(/.test(a)) return NaN;
        const js = a.replace(/px/g, '');
        return /^[\d.\s+\-*/()]+$/.test(js) ? Function(`return (${js})`)() : NaN;
      });
      if (nums.some((n) => !Number.isFinite(n))) return m;
      const n = fn === 'calc' ? nums[0] : fn === 'min' ? Math.min(...nums) : fn === 'max' ? Math.max(...nums) : Math.max(nums[0], Math.min(nums[1], nums[2]));
      return `${Math.round(n * 1000) / 1000}${unit}`;
    });
  } while (v !== prev);
  return v;
}
