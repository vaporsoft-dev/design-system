// Converts a component's HTML snippet into WPF and Avalonia XAML.
//
// Interactive parts (buttons, fields, checkboxes, sliders...) become real
// controls with the Vaporsoft control styles (controls.mjs). Everything
// else is laid out from the CSS the browser would apply: each element's
// computed style (css.mjs) becomes a Border, a panel or a TextBlock with the
// same sizes, colours and fonts, using the token brushes so it follows the
// theme. Anything the XAML side can't draw the same way (absolute
// positioning, generated content, animation, gradients) makes the whole
// snippet web-only, with the reason, instead of a lookalike.

import { parseHtml, classes, elements, textOf } from './html.mjs';
import { computed, insetEdges, pseudoElements, px, color as cssColor } from './css.mjs';
import { brushKey, fontKey, fontWeight, argbOf } from './resources.mjs';
import { matchControl } from './controls.mjs';
import { findIcon } from './icon-match.mjs';
import { flatten, parseSvg, toXamlPath, fmt as svgFmt } from './svg.mjs';
import { WebOnly } from './errors.mjs';
import { raise } from './line-height.mjs';
import { isPlaced, isContainer, place, wrap, ratio } from './layer.mjs';
import { backgroundLayers, patternedEdges } from './paint.mjs';
import { parseTransform, transformAttrs, animationOf, resetMotion } from './motion.mjs';

export { WebOnly };


const BLOCK = new Set(['block', 'flex', 'grid', 'list-item', 'table', 'flow-root', 'table-cell', 'table-row']);
const fmt = (n) => String(Math.round(n * 100) / 100);
const res = (key) => (key ? { res: key } : undefined);

// ---------- computed styles ----------

// Snippets sit in a page body, so the body's type and colour apply to them.
const PAGE = [{ tag: 'html', cls: [] }, { tag: 'body', cls: [] }];

// Browser defaults for elements the CSS doesn't give a display.
const BLOCK_TAGS = new Set(['div', 'p', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'ul', 'ol', 'nav', 'section', 'header', 'footer', 'article', 'aside', 'main', 'figure', 'figcaption', 'dl', 'dt', 'dd', 'form', 'fieldset', 'blockquote', 'pre', 'hr', 'details', 'summary']);
const TABLE_DISPLAY = { table: 'table', thead: 'table-header-group', tbody: 'table-row-group', tfoot: 'table-footer-group', tr: 'table-row', td: 'table-cell', th: 'table-cell' };
const defaultDisplay = (tag) => (tag === 'li' ? 'list-item' : TABLE_DISPLAY[tag] ?? (BLOCK_TAGS.has(tag) ? 'block' : 'inline'));

export function styleOf(path) {
  const light = computed([...PAGE, ...path], { theme: 'light' });
  const dark = computed([...PAGE, ...path], { theme: 'dark' });
  const tag = path.at(-1)?.tag;
  for (const s of [light, dark]) {
    s.display ??= defaultDisplay(tag);
    if (tag === 'a' && path.at(-1).attrs?.href != null && !s['text-decoration'] && !s['text-decoration-line']) s['text-decoration-line'] = 'underline';
  }
  return { light, dark, get: (p) => light[p] };
}

function brush(cs, prop, name) {
  const key = brushKey(cs.light[prop], cs.dark[prop], name, cs.light.filter ? { light: cs.light.filter, dark: cs.dark.filter } : null);
  return key === undefined ? undefined : key;
}

function thickness(cs, kind) {
  const side = (s) => {
    if (kind === 'border') {
      const style = cs.get(`border-${s}-style`);
      if (!style || style === 'none' || style === 'hidden') return 0;
      return px(cs.get(`border-${s}-width`)) ?? 0;
    }
    return px(cs.get(`${kind}-${s}`)) ?? 0;
  };
  const [t, r, b, l] = ['top', 'right', 'bottom', 'left'].map(side);
  if (t === r && r === b && b === l) return t ? fmt(t) : null;
  if (t === b && l === r) return `${fmt(l)},${fmt(t)}`;
  return [l, t, r, b].map(fmt).join(',');
}

// Positioning, transforms, animation, gradients and patterns are drawn
// (layer.mjs, motion.mjs, paint.mjs); what is left can't be matched.
function unsupported(cs) {
  const L = cs.light;
  if (L.position === 'sticky') return 'uses position: sticky';
  if (/url\(/.test(L['background-image'] || '')) return 'uses a background image';
  if (L['clip-path'] && L['clip-path'] !== 'none' && !clipShare(L['clip-path'])) return `uses clip-path: ${L['clip-path']}`;
  if (L.mask || L['mask-image']) return 'uses a mask';
  return null;
}

// clip-path: inset() that cuts one side by a share of the box: a hard-edged
// opacity mask (0 0 0 52% keeps the right 48%).
function clipShare(v) {
  const m = /^inset\(([^)]*)\)$/.exec(v.trim());
  if (!m) return null;
  const [t, r = t, b = t, l = r] = m[1].split(/\s+/);
  const cut = [t, r, b, l].map((x) => (x === '0' || x === '0px' ? 0 : x.endsWith('%') ? parseFloat(x) / 100 : NaN));
  if (cut.some((x) => !Number.isFinite(x)) || cut.filter(Boolean).length > 1) return null;
  const i = cut.findIndex(Boolean);
  return i < 0 ? { side: null } : { side: ['top', 'right', 'bottom', 'left'][i], share: cut[i] };
}

// Classes that js/vaporsoft.js toggles to open a part of a component: the
// closed form is drawn with what the open one shows, and vs:Disclosure
// (Behaviours.cs) switches between them, as the page script does.
export const JS_STATES = [['acc-i', 'op']];

// The path with the nearest such parent opened (or, with flip, opened or
// closed, whichever it isn't), or null when no parent has one.
export function openPath(path, flip = false) {
  for (let i = path.length - 2; i >= 0; i--) {
    const hit = JS_STATES.find(([k]) => path[i].cls?.includes(k));
    if (!hit) continue;
    const has = path[i].cls.includes(hit[1]);
    if (has && !flip) return null;
    const cls = has ? path[i].cls.filter((c) => c !== hit[1]) : [...path[i].cls, hit[1]];
    return [...path.slice(0, i), { ...path[i], cls }, ...path.slice(i + 1)];
  }
  return null;
}

// Visually hidden (the screen-reader-only pattern): nothing to draw.
const hidden = (cs) => /^inset\(50%\)$/.test(cs.get('clip-path') || '') || (isPlaced(cs) && px(cs.get('width')) === 1 && px(cs.get('height')) === 1);


// ---------- text ----------

const collapse = (s) => s.replace(/\s+/g, ' ');

function textProps(cs, inherited, kind) {
  const a = {};
  const set = (k, v) => {
    if (v != null && inherited[k] !== JSON.stringify(v)) a[k] = v;
  };
  const font = fontKey(cs.get('font-family'));
  set('FontFamily', font ? { res: font } : cs.get('font-family') ? cs.get('font-family').replace(/["']/g, '') : null);
  const size = px(cs.get('font-size'));
  set('FontSize', size != null ? fmt(size) : null);
  set('FontWeight', fontWeight(cs.get('font-weight')));
  const fg = brush(cs, 'color', `${kind}.Text`);
  if (fg) set('Foreground', { res: fg });
  const ls = cs.get('letter-spacing');
  if (ls && ls !== 'normal' && ls !== '0') {
    const v = ls.endsWith('em') ? parseFloat(ls) * (size ?? 16) : px(ls);
    if (v) set('LetterSpacing', { av: fmt(v) });
  }
  return a;
}

function lineHeight(cs) {
  const lh = cs.get('line-height');
  if (!lh || lh === 'normal') return null;
  const size = px(cs.get('font-size')) ?? 16;
  const v = /px$/.test(lh) ? px(lh) : parseFloat(lh) * size;
  // Tighter than the font's own line, XAML would clip tall glyphs; the
  // natural line is within a pixel or two there.
  if (v < size * 1.15) return null;
  return Number.isFinite(v) ? fmt(v) : null;
}

const transformText = (s, cs) => {
  const t = cs.get('text-transform');
  if (t === 'uppercase') return s.toUpperCase();
  if (t === 'lowercase') return s.toLowerCase();
  return s;
};

// ---------- converter ----------

class Converter {
  constructor(name) {
    this.name = name;
    this.uses = new Set(); // control style keys used
    this.counters = {}; // CSS counters, for content: counter(x)
  }

  // What the box model adds around a converted element: background layers,
  // dashed edges, a transform, an animation, and its place in its
  // containing block's layer. over holds positioned children (and ::before or
  // ::after) that this element places, or passes up when it isn't positioned.
  finish(node, cs, here, kind, { isRoot = false, over = [], cb = {} } = {}) {
    if (!node) return node;
    const placed = !isRoot && isPlaced(cs);
    const under = backgroundLayers({ light: cs.light, dark: cs.dark }, kind);
    const edges = patternedEdges(cs, kind);
    if (edges.length) {
      const solid = ['top', 'right', 'bottom', 'left'].filter((s) => (px(cs.get(`border-${s}-width`)) ?? 0) > 0 && /solid/.test(cs.get(`border-${s}-style`) || ''));
      if (solid.length) throw new WebOnly(`${describe(here.at(-1))} mixes dashed and solid border sides`);
      delete (node.innermost || node).a.BorderBrush;
      delete node.a.BorderBrush;
      for (const e of edges) e.edge && (e.onBorder = true);
    }
    if (under.length && node.t === 'Border' && node.a.Background) {
      under.unshift({ t: 'Border', a: { Background: node.a.Background, 'vs:Layer.Left': '0', 'vs:Layer.Top': '0', 'vs:Layer.Right': '0', 'vs:Layer.Bottom': '0' }, c: [] });
      delete node.a.Background;
    }
    const clip = clipShare(cs.get('clip-path') || '');
    let mask = null;
    if (clip?.side) {
      const keep = 1 - clip.share, vertical = clip.side === 'top' || clip.side === 'bottom';
      const from = clip.side === 'left' || clip.side === 'top';
      const at = from ? clip.share : keep;
      mask = { vertical, at, from };
    }
    // Animation: a colour change is a second layer that fades.
    // Its size, when it is known in pixels: set, or the whole of a containing block of known size.
    const fills = (a, b) => px(cs.get(a)) === 0 && px(cs.get(b)) === 0;
    const size = { w: px(cs.get('width')) ?? (placed && fills('left', 'right') ? cb.w : null), h: px(cs.get('height')) ?? (placed && fills('top', 'bottom') ? cb.h : null) };
    const am = animationOf(cs, here, size, kind);
    if (am?.colourLayer) {
      node.a.Background = { res: am.colourLayer.base };
      const top = { t: 'Border', a: { Background: { res: am.colourLayer.top }, Opacity: '0' }, c: [], anim: am.colourLayer.anim };
      if (node.t === 'Border' && !node.c?.length) node.c = [top];
      else under.push({ ...top, a: { ...top.a, 'vs:Layer.Left': '0', 'vs:Layer.Top': '0', 'vs:Layer.Right': '0', 'vs:Layer.Bottom': '0' } });
    }
    let out = wrap(node, { under: [...under, ...edges], over: isRoot || isContainer(cs) ? over : [] });
    if (!(isRoot || isContainer(cs)) && over.length) out.pending = [...(out.pending || []), ...over];
    if (am?.anim?.tracks.length) out.anim = am.anim;
    if (mask) out.mask = mask;
    // aspect-ratio on a box whose width comes from its parent: the layer keeps the ratio.
    const ar = /^([\d.]+)\s*\/\s*([\d.]+)$/.exec(cs.get('aspect-ratio') || '');
    if (ar && !out.a.Height) out = ratio(out, ar[1] / ar[2]);
    // A static transform; a move by a share of the box's own size needs the layer.
    // The outermost element's place on the page (a fixed toast, a centred
    // pager) isn't part of the snippet: its transform is left out then.
    const rootPlaced = isRoot && /^(absolute|fixed)$/.test(cs.get('position') || '');
    const tf = rootPlaced ? { ops: [] } : parseTransform(cs.get('transform'), placed ? {} : { w: size.w, h: size.h });
    if ((tf.shiftX || tf.shiftY) && !placed) throw new WebOnly(`${describe(here.at(-1))} moves by a share of a size the XAML doesn't know`);
    Object.assign(out.a, transformAttrs(tf.ops, cs));
    // A part that turns when the page script opens its parent (an accordion's
    // chevron): the turn of the open state, for vs:Disclosure to apply.
    const other = openPath(here, true);
    if (other) {
      const isOpen = JS_STATES.some(([k, c]) => here.some((e) => e.cls?.includes(k) && e.cls.includes(c)));
      const openTf = (isOpen ? cs : styleOf(other)).get('transform') || 'none', shutTf = (isOpen ? styleOf(other) : cs).get('transform') || 'none';
      const turn = /^rotate\((-?[\d.]+)deg\)$/.exec(openTf.trim());
      if (openTf !== shutTf && turn && shutTf === 'none') {
        out.a['vs:Disclosure.Turn'] = turn[1];
        out.a.RenderTransformOrigin = { wpf: '0.5,0.5', av: null };
      }
    }
    if (placed) {
      place(out, cs, { x: tf.shiftX, y: tf.shiftY });
      out.placed = true;
    }
    return out;
  }

  node(n, path, inherited, isRoot = false, sib = {}) {
    if (n.tag === '#text') return null;
    const entry = { tag: n.tag, cls: classes(n), attrs: n.attrs, style: n.attrs.style, node: n, ...sib };
    const here = [...path, entry];

    if (n.tag === 'svg') {
      const cs = styleOf(here);
      if (cs.get('display') === 'none') return null;
      return this.finish(findIcon(n.source, cs) ?? drawing(n.source, here, cs, entry), cs, here, entry.cls[0] || 'svg', { isRoot });
    }
    if (styleOf(here).get('display') === 'none') {
      // Hidden only until the page script opens its parent (a closed accordion
      // section): drawn as it looks open, and hidden until a click opens it.
      const open = openPath(here);
      if (!open || styleOf(open).get('display') === 'none') return null;
      const x = this.node(n, open.slice(0, -1), inherited, isRoot, sib);
      if (x) x.a.IsVisible = { av: 'False', wpf: null }, x.a.Visibility = { wpf: 'Collapsed', av: null };
      return x;
    }
    const control = matchControl(n, here, this);
    if (control) return isPlaced(styleOf(here)) && !isRoot ? this.finish(control, styleOf(here), here, entry.cls[0] || n.tag) : control;

    const cs = styleOf(here);
    if (hidden(cs)) return null;
    const why = unsupported(cs, isRoot);
    if (why) throw new WebOnly(`${describe(entry)} ${why}`);
    for (const [name, by] of counterSteps(cs.get('counter-reset'), 0)) this.counters[name] = by;
    for (const [name, by] of counterSteps(cs.get('counter-increment'), 1)) this.counters[name] = (this.counters[name] ?? 0) + by;
    const gen = this.generated(here, cs, entry);
    // A text input outside a field well (a code input's hidden box): a plain
    // TextBox with the input's own box, here usually see-through over cells.
    if (n.tag === 'input' && /^(text|number|tel|email|search|password)?$/.test(n.attrs.type || '')) {
      const box = this.box(cs, entry.cls[0] || 'input', isRoot) ?? { t: 'Border', a: {} };
      const a = { ...box.a, Background: box.a.Background ?? 'Transparent', BorderThickness: box.a.BorderThickness ?? '0', Padding: box.a.Padding ?? '0', MinHeight: '0' };
      delete a.BorderBrush;
      if (n.attrs.value) a.Text = n.attrs.value;
      if (n.attrs.placeholder) a.PlaceholderText = { av: n.attrs.placeholder };
      if (n.attrs.maxlength) a.MaxLength = n.attrs.maxlength;
      if (n.attrs['aria-label']) a['AutomationProperties.Name'] = n.attrs['aria-label'];
      if (n.attrs.inputmode === 'numeric') a['vs:Code.Digits'] = { av: 'True', wpf: 'True' };
      return this.finish({ t: 'TextBox', a, c: [] }, cs, here, entry.cls[0] || 'input', { isRoot });
    }
    if (['input', 'textarea', 'select', 'button', 'canvas', 'video', 'img', 'iframe'].includes(n.tag))
      throw new WebOnly(`${describe(entry)} has no XAML mapping yet`);
    if (n.tag === 'table') return this.finish(this.table(n, here, cs, inherited), cs, here, entry.cls[0] || 'table', { isRoot });

    const kind = entry.cls[0] || n.tag;
    const textHere = textProps(cs, inherited, kind);
    const childInherited = { ...inherited };
    for (const [k, v] of Object.entries(textHere)) childInherited[k] = JSON.stringify(v);

    // Positioned children don't take part in the flow: this element places
    // them (or passes them up to its positioned ancestor).
    const over = [...(gen.over || [])];
    // A ::before is painted first, so positioned children (a timeline's marks) cover it.
    if (!hasBox(cs) && elements(n).some((c) => styleOf([...here, { tag: c.tag, cls: classes(c), attrs: c.attrs, style: c.attrs.style, node: c }]).get('position') === 'relative'))
      for (const k of over) if (k.first && !k.z) k.z = -1;
    for (const k of over) delete k.first;
    const items = this.items(n, here, cs, childInherited, gen).filter((it) => {
      if (it.node?.pending) { over.push(...it.node.pending); delete it.node.pending; }
      if (it.node?.placed) { delete it.node.placed; over.push(it.node); return false; }
      return true;
    });
    const box = this.box(cs, kind, isRoot);
    const body = n.tag === 'li' && cs.get('display') === 'list-item' ? listItem(this.content(n, here, cs, box, items, textHere), cs, sib.index ?? 0) : this.content(n, here, cs, box, items, textHere);
    const done = this.finish(body, cs, here, kind, { isRoot, over });
    // Positioned children stand beside the flow in the layer, so the text properties go on the layer itself.
    if (done?.t === 'vs:Layer' && over.some(hasText)) {
      const text = prefixText(textHere);
      for (const k of Object.keys(text)) delete body.a[k];
      Object.assign(done.a, text);
    }
    return done;
  }

  // An element's box around its content.
  content(n, here, cs, box, items, textHere) {
    // An empty element: its box if it has one, else a placeholder that only
    // a grid keeps (it still takes a cell there).
    if (!items.length) return box ?? { t: 'Border', a: {}, c: [], empty: true };
    let inner;
    if (items.length === 1 && items[0].text) {
      inner = { t: 'TextBlock', a: { ...textHere, ...items[0].a }, runs: items[0].runs };
      Object.assign(inner.a, selfAlign(cs));
    } else {
      inner = this.panel(cs, items);
      if (Object.keys(textHere).length && hasText(inner)) Object.assign(inner.a, prefixText(textHere));
    }
    // A panel holding one thing is just that thing.
    if (inner.t === 'StackPanel' && inner.c.length === 1 && !Object.keys(inner.a).length) inner = inner.c[0];
    // A box that scrolls (overflow: auto or scroll) holds its content in a ScrollViewer.
    const over = (axis) => cs.get(`overflow-${axis}`) ?? cs.get('overflow')?.split(/\s+/)[axis === 'x' ? 0 : 1] ?? cs.get('overflow');
    if (/auto|scroll/.test(`${over('x')} ${over('y')}`)) {
      const bar = (axis) => (/auto|scroll/.test(over(axis) || '') ? (cs.get('scrollbar-width') === 'none' ? 'Hidden' : 'Auto') : 'Disabled');
      inner = { t: 'ScrollViewer', a: { HorizontalScrollBarVisibility: bar('x'), VerticalScrollBarVisibility: bar('y') }, c: [inner] };
    }
    if (!box) return inner;
    // A box that only places its content (margin, size) needs no Border of its own.
    const BOXY = ['Background', 'BorderBrush', 'Padding', 'CornerRadius', 'ClipToBounds', 'Opacity'];
    if (!box.innermost && !Object.keys(box.a).some((k) => BOXY.includes(k)) && !Object.keys(box.a).some((k) => k in inner.a && inner.a[k] !== box.a[k])) {
      Object.assign(inner.a, box.a);
      return inner;
    }
    (box.innermost || box).c = [inner];
    return box;
  }

  // ::before and ::after that sit in the flow: a piece of text (a tag's #)
  // or a plain box (a rule line). Positioned or patterned ones stay web-only.
  generated(here, cs, entry) {
    const out = {};
    if (!pseudoElements(here).length) return out;
    const why = (what) => `${describe(entry)} ${what}`;
    for (const which of ['before', 'after']) {
      const p = styleOf([...here, { ...entry, el: which }]);
      const content = p.get('content');
      if (!content || content === 'none' || content === 'normal') continue;
      const off = unsupported(p, false);
      if (off) throw new WebOnly(why(`has a ::${which} that ${off}`));
      for (const [name, by] of counterSteps(p.get('counter-reset'), 0)) this.counters[name] = by;
      for (const [name, by] of counterSteps(p.get('counter-increment'), 1)) this.counters[name] = (this.counters[name] ?? 0) + by;
      const counter = /^counter\(([\w-]+)\)$/.exec(content.trim());
      const text = counter ? [null, '"', String(this.counters[counter[1]] ?? 0)] : /^(["'])(.*)\1$/.exec(content.trim());
      if (!text) throw new WebOnly(why(`fills a ::${which} with ${content}`));
      if (['top', 'right', 'bottom', 'left'].some((sd) => /double/.test(p.get(`border-${sd}-style`) || ''))) throw new WebOnly(why(`draws a double-lined ::${which}`));
      const kind = `${entry.cls[0] || entry.tag}.${which}`;
      const pentry = [...here, { ...entry, el: which }];
      // A positioned, patterned, moved or animated ::before or ::after is a box of its own.
      const own = isPlaced(p) || (hasBox(p) && text[2]) || hasBox(p) && (backgroundLayers({ light: p.light, dark: p.dark }, kind).length || patternedEdges(p, kind).length) ||
        (p.get('transform') || 'none') !== 'none' || (p.get('animation') || 'none') !== 'none';
      if (own) {
        let node = this.box(p, kind, false) ?? { t: 'Border', a: {}, c: [] };
        if (text[2]) {
          const tb = { t: 'TextBlock', a: { ...runProps(p, cs, kind), ...textBlockProps(p) }, runs: [{ text: transformText(text[2], p), a: {} }] };
          if (tb.a.TextAlignment) tb.a.HorizontalAlignment = 'Stretch';
          (node.innermost || node).c = [tb];
        }
        node = this.finish(node, p, pentry, kind, { cb: { w: px(cs.get('width')), h: px(cs.get('height')) } });
        if (node.placed) { delete node.placed; node.first = which === 'before'; (out.over ??= []).push(node); }
        else if (node.pending) throw new WebOnly(why(`places boxes inside a ::${which}`));
        else out[which] = { node, cs: p };
        continue;
      }
      if (text[2]) {
        out[which] = { text: transformText(text[2], p), a: runProps(p, cs, entry.cls[0] || entry.tag) };
      } else {
        const node = this.box(p, `${entry.cls[0] || entry.tag}.${which}`, false);
        if (node) out[which] = { node, cs: p };
      }
    }
    return out;
  }

  // Children grouped into flow items: blocks, and runs of inline text.
  items(n, path, parentCs, inherited, gen = {}) {
    const out = [];
    let runs = null;
    // white-space: pre keeps spaces as written (code lines).
    const pre = /^pre|break-spaces/.test(parentCs.get('white-space') || '');
    const flushRuns = () => {
      if (runs) {
        const lead = !pre && /^\s/.test(runs[0].text), trail = !pre && /\s$/.test(runs.at(-1).text);
        if (!pre) trimRuns(runs);
        // A Run has no margin. On a line that never wraps, a run with one
        // (a prompt sign set off from the command) becomes its own TextBlock.
        if (runs.some((r) => r.margin) && /nowrap|^pre$/.test(parentCs.get('white-space') || '')) {
          const c = runs.filter((r) => r.text).map((r) => ({ t: 'TextBlock', a: { ...textBlockProps(parentCs), ...r.a, ...(r.margin ? { Margin: `${fmt(r.margin[0])},0,${fmt(r.margin[1])},0` } : {}) }, runs: [{ text: r.text, a: {} }] }));
          out.push({ node: { t: 'StackPanel', a: { Orientation: 'Horizontal' }, c }, cs: null, inline: true, lead, trail });
        } else if (runs.some((r) => r.text)) out.push({ text: true, runs, a: textBlockProps(parentCs), lead, trail });
      }
      runs = null;
    };
    const flex = /flex|grid/.test(parentCs.get('display') || '');
    const els = elements(n);
    const entries = new Map();
    els.forEach((c, i) => {
      const sameType = els.filter((e) => e.tag === c.tag);
      entries.set(c, { tag: c.tag, cls: classes(c), attrs: c.attrs, style: c.attrs.style, node: c, index: i, count: els.length, typeIndex: sameType.indexOf(c), typeCount: sameType.length, prev: i ? entries.get(els[i - 1]) : null });
    });
    const addGenerated = (g) => {
      if (!g) return;
      if (g.node) { flushRuns(); out.push(g); return; }
      (runs ??= []).push(g);
      if (flex) flushRuns();
    };
    addGenerated(gen.before);
    for (const c of n.children) {
      if (c.tag === '#text') {
        const t = pre ? c.text : collapse(c.text);
        if (!t.trim() && flex) continue;
        if (flex && runs) flushRuns();
        (runs ??= []).push({ text: transformText(t, parentCs), a: {} });
        if (flex) flushRuns();
        continue;
      }
      const entry = entries.get(c);
      const cs = c.tag === 'svg' ? null : styleOf([...path, entry]);
      const inline = cs && !flex && !BLOCK.has(cs.get('display') || 'inline') && !hasBox(cs) && elements(c).length === 0 &&
        !matchControl(c, [...path, entry], null) && !pseudoElements([...path, entry]).length;
      if (inline && cs.get('display') !== 'none') {
        const run = { text: transformText(collapse(c.children.map((x) => x.text || '').join('')), cs), a: runProps(cs, parentCs, entry.cls[0] || c.tag) };
        const ml = px(cs.get('margin-left')) ?? 0, mr = px(cs.get('margin-right')) ?? 0;
        if (ml || mr) run.margin = [ml, mr];
        (runs ??= []).push(run);
        continue;
      }
      flushRuns();
      const { index, count, typeIndex, typeCount, prev } = entry;
      const x = this.node(c, path, inherited, false, { index, count, typeIndex, typeCount, prev });
      if (x) out.push({ node: x, cs, entry, path });
    }
    addGenerated(gen.after);
    flushRuns();
    return out;
  }

  box(cs, kind, isRoot) {
    const a = {};
    const bg = brush(cs, 'background-color', `${kind}.Background`);
    if (bg) a.Background = { res: bg };
    const bt = thickness(cs, 'border');
    if (bt) {
      const sides = ['top', 'right', 'bottom', 'left'].filter((s) => (px(cs.get(`border-${s}-width`)) ?? 0) > 0 && cs.get(`border-${s}-style`) !== 'none');
      const keys = sides.map((s) => brush(cs, `border-${s}-color`, `${kind}.Border`));
      if (new Set(keys).size > 1) return this.splitBorder(cs, kind, sides, keys, a);
      // A transparent border still takes its space.
      if (keys[0]) a.BorderBrush = { res: keys[0] };
      a.BorderThickness = bt;
    }
    shadow(cs, kind, a);
    const rings = a.BoxShadow ? null : insetRings(cs, kind);
    const r = px(cs.get('border-radius'));
    if (r) a.CornerRadius = fmt(r);
    const p = thickness(cs, 'padding');
    if (p) a.Padding = p;
    Object.assign(a, sizeProps(cs, isRoot));
    if (/^inline/.test(cs.get('display') || '')) a.HorizontalAlignment = 'Left';
    const op = parseFloat(cs.get('opacity'));
    if (op < 1) a.Opacity = fmt(op);
    if (cs.get('overflow') === 'hidden') a.ClipToBounds = 'True';
    if (!Object.keys(a).length && !rings) return null;
    const node = { t: 'Border', a, c: [] };
    if (rings) {
      // Inset rings in two colours: nested borders, outermost band first.
      let at = node;
      for (const band of rings) {
        const inner = { t: 'Border', a: { BorderBrush: { res: band.key }, BorderThickness: fmt(band.width) }, c: [] };
        at.c = [inner];
        at = inner;
      }
      if (a.Padding) { at.a.Padding = a.Padding; delete a.Padding; }
      node.innermost = at;
    }
    return node;
  }

  // One XAML Border has one brush; sides in two colours become two borders.
  splitBorder(cs, kind, sides, keys, a) {
    const groups = new Map();
    sides.forEach((s, i) => groups.set(keys[i], [...(groups.get(keys[i]) || []), s]));
    const [[k1, s1], [k2, s2]] = [...groups.entries()].sort((x, y) => x[1].length - y[1].length);
    if (groups.size > 2) throw new WebOnly(`.${kind} has borders in more than two colours`);
    const t = (list) => ['left', 'top', 'right', 'bottom'].map((s) => (list.includes(s) ? fmt(px(cs.get(`border-${s}-width`))) : '0')).join(',');
    const outer = { t: 'Border', a: { ...a, BorderBrush: res(k1), BorderThickness: t(s1) }, c: [] };
    const r = px(cs.get('border-radius'));
    if (r) outer.a.CornerRadius = fmt(r);
    Object.assign(outer.a, sizeProps(cs));
    const inner = { t: 'Border', a: { BorderBrush: res(k2), BorderThickness: t(s2) }, c: [] };
    const p = thickness(cs, 'padding');
    if (p) inner.a.Padding = p;
    outer.c = [inner];
    outer.innermost = inner;
    return outer;
  }

  panel(cs, items) {
    const display = cs.get('display') || 'block';
    const isFlex = /flex/.test(display);
    const dir = isFlex && /column/.test(cs.get('flex-direction') || '') ? 'Vertical' : isFlex ? 'Horizontal' : 'Vertical';
    const gapProp = dir === 'Horizontal' ? 'column-gap' : 'row-gap';
    const gap = px(cs.get(gapProp) ?? cs.get('gap')?.split(/\s+/)[dir === 'Horizontal' ? 1 : 0] ?? cs.get('gap')) ?? 0;
    const align = cs.get('align-items');
    const justify = cs.get('justify-content');

    // order: flex and grid items are laid out by it, then by their place in the markup.
    if (/flex|grid/.test(display) && items.some((it) => parseInt(it.cs?.get('order'), 10))) {
      const ord = (it) => parseInt(it.cs?.get('order'), 10) || 0;
      items = items.map((it, i) => [it, i]).sort((a, b) => ord(a[0]) - ord(b[0]) || a[1] - b[1]).map(([it]) => it);
    }
    if (/grid/.test(display)) return this.grid(cs, items);
    items = items.filter((it) => !it.node?.empty);

    // Inline-level boxes in a block, or a wrapping flex line, flow and wrap.
    const inlineBoxes = !isFlex && items.length > 1 && items.every((it) => it.cs && /^inline/.test(it.cs.get('display')));
    // Text beside inline boxes (a gutter, then the line) shares one line.
    // An <svg> is inline too, unless the stylesheet makes it a block.
    const inlineItem = (it) => it.inline || (it.cs ? /^inline/.test(it.cs.get('display')) : it.entry?.tag === 'svg' && !/^(block|flex|grid)/.test(styleOf([...(it.path || []), it.entry]).get('display') || ''));
    const inlineMix = !isFlex && !inlineBoxes && items.length > 1 && items.some((it) => it.text) && items.every((it) => it.text || inlineItem(it));
    if (inlineMix) {
      const space = Math.round((px(cs.get('font-size')) ?? 16) * 0.27);
      const kids = items.map((it, i) => {
        const k = it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node;
        const prev = items[i - 1];
        if (prev && (prev.trail || it.lead)) k.a.Margin = `${space},0,0,0`;
        return k;
      });
      return { t: 'StackPanel', a: { Orientation: 'Horizontal' }, c: kids };
    }
    // A wrapping line whose items grow or push apart reads as one stretchy
    // row in a desktop window: the Grid below, which doesn't wrap.
    const stretchy = items.some((it) => it.cs && (parseFloat(it.cs.get('flex-grow') ?? (/^[\d.]+/.exec(it.cs.get('flex') || '') || [0])[0]) > 0 || it.cs.get('margin-left') === 'auto'));
    if (inlineBoxes || (isFlex && dir === 'Horizontal' && cs.get('flex-wrap') === 'wrap' && !stretchy)) {
      const kids = items.map((it) => (it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node));
      // Between inline boxes the browser draws the space character.
      const space = inlineBoxes ? Math.round((px(cs.get('font-size')) ?? 16) * 0.27) : gap;
      const rowGap = px(cs.get('row-gap') ?? cs.get('gap')?.split(/\s+/)[0]) ?? (inlineBoxes ? 0 : gap);
      if (align === 'center') for (const k of kids) k.a.VerticalAlignment = 'Center';
      return { t: 'WrapPanel', a: { Orientation: 'Horizontal' }, gap: { Horizontal: space, Vertical: rowGap }, c: kids };
    }

    const kids = items.map((it) => (it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node));
    // A block with a percentage width (a progress fill) takes that share of
    // the line: a Grid with star columns.
    if (dir === 'Vertical') kids.forEach((k, i) => {
      const pct = /^([\d.]+)%$/.exec(items[i].cs?.get('width') || '');
      if (!pct || +pct[1] >= 100) return;
      const inner = { ...k, a: { ...k.a, 'Grid.Column': '0' } };
      delete inner.a.HorizontalAlignment;
      const outer = { t: 'Grid', a: {}, tracks: { cols: [`${fmt(+pct[1])}*`, `${fmt(100 - pct[1])}*`] }, c: [inner] };
      for (const p of ['Margin', 'Grid.Row', 'Grid.Column', 'Grid.ColumnSpan', 'Grid.RowSpan']) if (k.a[p] != null) { outer.a[p] = k.a[p]; if (p !== 'Grid.Column') delete inner.a[p]; }
      if (k.a['Grid.Column'] == null) inner.a['Grid.Column'] = '0';
      kids[i] = outer;
    });
    if (dir === 'Horizontal' && VALIGN[align] && VALIGN[align] !== 'Top') for (const k of kids) k.a.VerticalAlignment = VALIGN[align];
    // Flex items stretch across the line by default; a Button doesn't.
    if (isFlex && (!align || /stretch|normal/.test(align))) for (const k of kids) if (/Button$/.test(k.t) && !k.a[dir === 'Horizontal' ? 'Height' : 'Width']) k.a[dir === 'Horizontal' ? 'VerticalAlignment' : 'HorizontalAlignment'] ??= 'Stretch';
    // flex-grow (or the flex shorthand's first number) becomes a star weight.
    const grows = items.map((it) => {
      if (!it.cs) return 0;
      const g = parseFloat(it.cs.get('flex-grow') ?? (/^[\d.]+/.exec(it.cs.get('flex') || '') || [0])[0]);
      return g > 0 ? g : 0;
    });
    const autoLeft = items.map((it) => it.cs && it.cs.get(dir === 'Horizontal' ? 'margin-left' : 'margin-top') === 'auto');
    const spread = isFlex && /space-between/.test(justify || '') && kids.length > 1;
    if (isFlex && (grows.some(Boolean) || autoLeft.some(Boolean) || spread)) {
      // A flex line that stretches or pushes items apart: a Grid with star tracks.
      const tracks = [];
      const placed = [];
      kids.forEach((k, i) => {
        // Growing items take the free space first; auto margins and
        // space-between only share what is left, which is then nothing.
        if (!grows.some(Boolean) && (autoLeft[i] || (spread && i > 0))) tracks.push('*');
        placed.push([k, tracks.length]);
        tracks.push(grows[i] ? (grows[i] === 1 ? '*' : `${fmt(grows[i])}*`) : 'Auto');
      });
      for (const [k, i] of placed) k.a[dir === 'Horizontal' ? 'Grid.Column' : 'Grid.Row'] = String(i);
      // A growing item fills its share of the line (a Button would sit at its start).
      kids.forEach((k, i) => { if (grows[i] && /Button$/.test(k.t)) k.a[dir === 'Horizontal' ? 'HorizontalAlignment' : 'VerticalAlignment'] = 'Stretch'; });
      return { t: 'Grid', a: {}, tracks: { [dir === 'Horizontal' ? 'cols' : 'rows']: tracks }, gap: { [dir]: gap }, c: kids };
    }
    const a = {};
    if (dir === 'Horizontal') a.Orientation = 'Horizontal';
    if (isFlex && /^(center|flex-end|end|right)$/.test(justify || '')) {
      a[dir === 'Horizontal' ? 'HorizontalAlignment' : 'VerticalAlignment'] = justify === 'center' ? 'Center' : dir === 'Horizontal' ? 'Right' : 'Bottom';
    }
    if (/^inline/.test(display)) a.HorizontalAlignment ??= 'Left';
    return { t: 'StackPanel', a, gap: gap ? { [dir]: gap } : null, c: kids };
  }

  // A table: a Grid with a row per <tr> and a column per cell. Each cell is
  // a box of its own (its padding, background and borders), and a column
  // takes a share of the width by its longest text, as an auto table does.
  table(n, here, cs, inherited) {
    const kind = classes(n)[0] || 'table';
    const textHere = textProps(cs, inherited, kind);
    const childInherited = { ...inherited };
    for (const [k, v] of Object.entries(textHere)) childInherited[k] = JSON.stringify(v);
    const rows = [];
    const walk = (node, path) => {
      const els = elements(node);
      els.forEach((c, i) => {
        const e = { tag: c.tag, cls: classes(c), attrs: c.attrs, style: c.attrs.style, node: c, index: i, count: els.length, typeIndex: i, typeCount: els.length };
        if (c.tag === 'tr') rows.push({ tr: c, path: [...path, e] });
        else if (/^(thead|tbody|tfoot)$/.test(c.tag)) walk(c, [...path, e]);
        else throw new WebOnly(`${describe(e)} sits in a table where the XAML expects rows`);
      });
    };
    walk(n, here);
    const cells = [];
    const width = [];
    rows.forEach(({ tr, path }, r) => {
      const tds = elements(tr).filter((c) => c.tag === 'td' || c.tag === 'th');
      tds.forEach((td, col) => {
        if (td.attrs.colspan || td.attrs.rowspan) throw new WebOnly('spans table cells');
        const sib = { index: col, count: tds.length, typeIndex: col, typeCount: tds.length };
        const node = this.node(td, path, childInherited, false, sib) ?? { t: 'Border', a: {}, c: [] };
        node.a['Grid.Row'] = String(r);
        node.a['Grid.Column'] = String(col);
        delete node.a.HorizontalAlignment;
        // Cells of a row share its height, and what they hold stands in the middle of it.
        const held = (node.innermost || node).c?.[0];
        if (held && !/top|bottom|baseline/.test(styleOf([...path, { tag: td.tag, cls: classes(td), attrs: td.attrs, style: td.attrs.style, node: td, ...sib }]).get('vertical-align') || '')) held.a.VerticalAlignment ??= 'Center';
        cells.push(node);
        width[col] = Math.max(width[col] ?? 1, textOf(td).trim().length);
      });
    });
    const grid = { t: 'Grid', a: {}, tracks: { cols: width.map((w) => `${w}*`), rows: rows.map(() => 'Auto') }, c: cells };
    if (Object.keys(textHere).length) Object.assign(grid.a, prefixText(textHere));
    const box = this.box(cs, kind, false);
    if (!box) return grid;
    (box.innermost || box).c = [grid];
    return box;
  }

  grid(cs, items) {
    const cols = (cs.get('grid-template-columns') || 'none').trim();
    let n = 1;
    let tracks = ['*'];
    const rep = /^repeat\((\d+),\s*(?:minmax\([^)]*\)|1fr)\)$/.exec(cols);
    const track = (p) => {
      if (/^(auto|max-content|min-content)$/.test(p)) return 'Auto';
      const fr = /^(?:minmax\([^,]+,\s*)?([\d.]+)fr\)?$/.exec(p);
      if (fr) return `${+fr[1] === 1 ? '' : +fr[1]}*`;
      // min(300px, 85%) in a desktop window is the pixels.
      const mn = /^min\(([\d.]+px),\s*[\d.]+%\)$/.exec(p);
      if (mn) return fmt(px(mn[1]));
      return px(p) != null ? fmt(px(p)) : null;
    };
    // auto-fit / auto-fill: as many columns as fit a desktop window (1280 px),
    // auto-fit dropping the empty ones, as the browser does.
    const fit = /^repeat\((auto-fit|auto-fill),\s*minmax\((?:min\(100%,\s*)?([\d.]+)px\)?,\s*1fr\)\)$/.exec(cols);
    const gapPx = px(cs.get('column-gap') ?? (cs.get('gap') || '0').split(/\s+/).at(-1)) ?? 0;
    if (fit) {
      const room = Math.max(1, Math.floor((1280 + gapPx) / (+fit[2] + gapPx)));
      n = fit[1] === 'auto-fit' ? Math.max(1, Math.min(room, items.length)) : room;
      tracks = Array(n).fill('*');
    } else if (rep) { n = +rep[1]; tracks = Array(n).fill('*'); }
    else if (cols !== 'none') {
      // repeat(3, 6px) -> 6px 6px 6px; then split at top-level spaces.
      const flat = cols.replace(/repeat\((\d+),\s*([^()]*(?:\([^()]*\))?[^()]*)\)/g, (_, k, t) => Array(+k).fill(t.trim()).join(' '));
      const parts = [];
      let depth = 0, cur = '';
      for (const ch of flat) { if (ch === '(') depth++; if (ch === ')') depth--; if (depth === 0 && /\s/.test(ch)) { if (cur) parts.push(cur); cur = ''; } else cur += ch; }
      if (cur) parts.push(cur);
      tracks = parts.map(track);
      if (tracks.some((t) => t == null)) throw new WebOnly(`a grid uses columns the XAML can't match (${cols})`);
      n = tracks.length;
    }
    const kids = items.map((it) => (it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node));
    // Grid items are blocks: an inline element stretches across its cell.
    kids.forEach((k, i) => {
      const c = items[i].cs;
      if (c && /^inline/.test(c.get('display')) && !k.a.Width && k.a.HorizontalAlignment === 'Left') delete k.a.HorizontalAlignment;
    });
    // Auto-placement with an occupancy map: grid-column (2, 1 / -1, span 2)
    // and grid-row spans, the way the browser fills cells row by row.
    const taken = new Set();
    const free = (r, c, cs_, rs) => { for (let y = r; y < r + rs; y++) for (let x = c; x < c + cs_; x++) if (x >= n || taken.has(`${y},${x}`)) return false; return true; };
    let row = 0, col = 0, last = 0;
    kids.forEach((k, i) => {
      const gc = (items[i].cs?.get('grid-column') || '').trim();
      const gr = (items[i].cs?.get('grid-row') || '').trim();
      const fixed = /^(\d+)(?:\s*\/|$)/.exec(gc) ? Math.min(n, +/^(\d+)/.exec(gc)[1]) - 1 : null;
      const span = /^1\s*\/\s*-1$/.test(gc) ? n : Math.min(n, +(/span\s+(\d+)/.exec(gc)?.[1] || 1));
      const rspan = +(/span\s+(\d+)/.exec(gr)?.[1] || 1);
      if (span === n) col = 0;
      for (;;) {
        if (fixed != null && col > fixed) { row++; col = 0; continue; }
        const c = fixed ?? col;
        if (free(row, c, span, rspan)) { col = c; break; }
        if (++col + span > n) { row++; col = 0; }
      }
      for (let y = row; y < row + rspan; y++) for (let x = col; x < col + span; x++) taken.add(`${y},${x}`);
      if (n > 1) k.a['Grid.Column'] = String(col);
      if (span > 1) k.a['Grid.ColumnSpan'] = String(span);
      k.a['Grid.Row'] = String(row);
      if (rspan > 1) k.a['Grid.RowSpan'] = String(rspan);
      last = Math.max(last, row + rspan);
      col += span;
      if (col >= n) { row++; col = 0; }
    });
    const rows = Math.max(1, last);
    if (rows === 1) for (const k of kids) delete k.a['Grid.Row'];
    const pi = (cs.get('place-items') || '').split(/\s+/);
    const va = VALIGN[cs.get('align-items') || pi[0]], ha = ALIGN[cs.get('justify-items') || pi[1] || pi[0]];
    for (const k of kids) {
      if (va && va !== 'Top') k.a.VerticalAlignment = va;
      if (ha && ha !== 'Left') k.a.HorizontalAlignment = ha;
      // Grid items stretch across their cell by default; a Button doesn't.
      else if (!ha && /Button$/.test(k.t) && !k.a.Width) k.a.HorizontalAlignment ??= 'Stretch';
    }
    const gapParts = (cs.get('gap') || '0').split(/\s+/);
    const rowGap = px(cs.get('row-gap') ?? gapParts[0]) ?? 0;
    const colGap = px(cs.get('column-gap') ?? gapParts[1] ?? gapParts[0]) ?? 0;
    return { t: 'Grid', a: {}, tracks: { cols: n > 1 ? tracks : null, rows: rows > 1 ? Array(rows).fill('Auto') : null }, gap: { Horizontal: colGap, Vertical: rowGap }, c: kids };
  }
}

// Where a lone text item sits inside a flex or grid box.
// An inline SVG that isn't one of the icons is drawn as it is: its shapes
// become Paths on a Canvas in a Viewbox, painted from its attributes and
// the stylesheet in both themes. SVG text has no outlines here, so a
// drawing with text stays web-only.
const SVG_PAINT = ['fill', 'stroke', 'stroke-width', 'stroke-linecap', 'stroke-linejoin', 'stroke-opacity', 'fill-opacity',
  'font-family', 'font-size', 'font-weight', 'letter-spacing', 'text-anchor', 'text-transform'];

// How far each family's baseline sits below the top of its line (hhea
// ascender / units per em): SVG places text by its baseline, XAML by its top.
const ASCENT = { Michroma: 1.15625, 'Space Grotesk': 0.984, Inter: 0.96875, 'JetBrains Mono': 1.02, 'Noto Sans JP': 1.16 };
const firstFamily = (stack) => (stack || '').split(',')[0].trim().replace(/["']/g, '');
// A font stack, or its first family, as one of the token fonts.
const fontFor = (stack) => fontKey(stack) ?? Object.entries({ Michroma: 'Display', 'Space Grotesk': 'Heading', Inter: 'Body', 'JetBrains Mono': 'Mono', 'Noto Sans JP': 'Kanji' }).find(([f]) => f === firstFamily(stack))?.[1]?.replace(/^/, 'Vs.Font.');
const CAPS = { butt: 'Flat', square: 'Square', round: 'Round' };
const JOINS = { miter: 'Miter', round: 'Round', bevel: 'Bevel' };

function drawing(source, here, cs, entry) {
  const svg = parseSvg(source);
  const entryOf = (node) => ({ tag: node.tag, cls: (node.attrs.class || '').split(/\s+/).filter(Boolean), attrs: node.attrs });
  const flat = (theme) => {
    const css = (node, lineage) => {
      const chain = node === svg ? here : [...here, ...lineage.slice(1).map(entryOf), entryOf(node)];
      const c = computed([...PAGE, ...chain], { theme });
      // Attribute paints with var() resolve in the element's own context.
      const vars = SVG_PAINT.filter((k) => c[k] == null && /var\(/.test(node.attrs[k] || ''));
      const v = vars.length ? computed([...PAGE, ...chain.slice(0, -1), { ...chain.at(-1), style: vars.map((k) => `${k}:${node.attrs[k]}`).join(';') }], { theme }) : c;
      return Object.fromEntries(SVG_PAINT.filter((k) => v[k] != null).map((k) => [k, v[k]]));
    };
    try {
      return flatten(svg, { raw: true, css, textItem: true });
    } catch (e) {
      throw new WebOnly(`draws an SVG the XAML can't match (${e.message})`);
    }
  };
  const L = flat('light'), D = flat('dark');
  const kind = entry.cls[0] || 'svg';
  const paintKey = (pl, pd, part) => {
    if (!pl) return undefined;
    const key = pl.kind === 'current' ? brushKey(cs.light.color, cs.dark.color, `${kind}.Icon`) : brushKey(pl.value, pd?.value ?? pl.value, `${kind}.${part}`);
    if (!key) throw new WebOnly(`paints an SVG with a colour the XAML can't match (${pl.value})`);
    return { res: key };
  };
  const paths = L.items.map((it, i) => {
    const dk = D.items[i];
    if (it.text) return svgText(it, dk, paintKey, kind);
    const a = { Data: toXamlPath(it.segs, it.fillRule) };
    const fill = paintKey(it.fill, dk?.fill, 'Fill');
    const stroke = paintKey(it.stroke, dk?.stroke, 'Stroke');
    if (fill) a.Fill = fill;
    if (stroke) {
      a.Stroke = stroke;
      a.StrokeThickness = svgFmt(it.strokeWidth);
      const cap = CAPS[it.cap] || 'Flat', join = JOINS[it.join] || 'Miter';
      Object.assign(a, { StrokeStartLineCap: { wpf: cap, av: null }, StrokeEndLineCap: { wpf: cap, av: null }, StrokeLineJoin: { wpf: join, av: null } });
      Object.assign(a, { StrokeLineCap: { av: cap, wpf: null }, StrokeJoin: { av: join, wpf: null } });
      if (join === 'Miter') a.StrokeMiterLimit = svgFmt(it.miter);
    }
    const op = it.opacity * (fill && !stroke ? it.fill.opacity : stroke && !fill ? it.stroke.opacity : 1);
    if (op < 1) a.Opacity = svgFmt(op);
    if (it.clip) a.Clip = `M${svgFmt(it.clip.x0)},${svgFmt(it.clip.y0)}H${svgFmt(it.clip.x1)}V${svgFmt(it.clip.y1)}H${svgFmt(it.clip.x0)}Z`;
    return { t: 'Path', a, c: [] };
  });
  const attr = (k) => (svg.attrs[k] && /^[\d.]+(px)?$/.test(svg.attrs[k]) ? parseFloat(svg.attrs[k]) : null);
  const w = px(cs.get('width')) ?? attr('width') ?? L.width;
  const h = px(cs.get('height')) ?? attr('height') ?? (w * L.height) / L.width;
  // A percentage size fills the parent, as on the web: the Viewbox stretches
  // by default, so it gets no fixed size that could overflow its box.
  const pct = (k) => /%$/.test(cs.get(k) || '');
  const a = {};
  if (!pct('width')) a.Width = fmt(w);
  // width: 100% with height: auto scales the drawing to its width, as the Viewbox does.
  const autoHeight = px(cs.get('height')) == null && attr('height') == null;
  if (!pct('height') && !(pct('width') && autoHeight)) a.Height = fmt(h);
  // overflow: visible lets the drawing (its labels) reach past its box.
  if (cs.get('overflow') === 'visible') a.ClipToBounds = 'False';
  if (svg.attrs['aria-label']) a['AutomationProperties.Name'] = svg.attrs['aria-label'];
  return { t: 'Viewbox', a, c: [{ t: 'Canvas', a: { Width: svgFmt(L.width), Height: svgFmt(L.height) }, c: paths }] };
}

// SVG text as a TextBlock on the drawing's canvas, its baseline where the
// SVG puts it; text-anchor middle and end centre or right-align it on x.
function svgText(it, dk, paintKey, kind) {
  const t = it.text, st = t.style;
  const size = (parseFloat(st['font-size']) || 16) * t.scale;
  const family = firstFamily(st['font-family']);
  const top = t.y - (ASCENT[family] ?? 1) * size;
  const font = fontFor(st['font-family']);
  const content = st['text-transform'] === 'uppercase' ? t.content.toUpperCase() : t.content;
  const a = { Text: content, FontSize: fmt(size), 'Canvas.Top': fmt(top) };
  if (font) a.FontFamily = { res: font };
  const w = fontWeight(st['font-weight']);
  if (w && w !== 'Normal') a.FontWeight = w;
  const fill = paintKey(it.fill, dk?.fill, 'Text');
  if (fill) a.Foreground = fill;
  const ls = st['letter-spacing'];
  if (ls && ls !== 'normal' && parseFloat(ls)) a.LetterSpacing = { av: fmt(ls.endsWith('em') ? parseFloat(ls) * size : parseFloat(ls) * t.scale) };
  if (it.opacity < 1) a.Opacity = fmt(it.opacity);
  const anchor = st['text-anchor'] || 'start';
  const W = 4000; // room to centre or right-align in
  if (anchor === 'middle') Object.assign(a, { 'Canvas.Left': fmt(t.x - W / 2), Width: String(W), TextAlignment: 'Center' });
  else if (anchor === 'end') Object.assign(a, { 'Canvas.Left': fmt(t.x - W), Width: String(W), TextAlignment: 'Right' });
  else a['Canvas.Left'] = fmt(t.x);
  return { t: 'TextBlock', a, c: [] };
}

// A list item's marker hangs in the list's left padding, as in the browser.
const MARKERS = { disc: '•', circle: '◦', square: '▪' };
function listItem(node, cs, index) {
  const type = /none/.test(cs.get('list-style') || '') ? 'none' : cs.get('list-style-type') || 'none';
  const mark = type === 'decimal' ? `${index + 1}.` : MARKERS[type];
  if (!mark || !node) return node;
  const size = px(cs.get('font-size')) ?? 16;
  const w = Math.round(size * (type === 'decimal' ? 1.6 : 1.1));
  const marker = { t: 'TextBlock', a: { Text: mark, 'Grid.Column': '0', HorizontalAlignment: 'Right', Margin: `0,0,${fmt(Math.round(size * 0.45))},0` } };
  const lh = lineHeight(cs);
  if (lh) {
    marker.a.LineHeight = lh;
    marker.a.Raise = raise(fontKey(cs.get('font-family')), size, +lh);
  }
  const body = { ...node, a: { ...node.a, 'Grid.Column': '1' } };
  const [ml = 0, ...more] = (body.a.Margin || '0').split(',').map(Number);
  delete body.a.Margin;
  const a = { Margin: [ml - w, ...(more.length ? more : [0, 0, 0])].map(fmt).join(',') };
  return { t: 'Grid', a, tracks: { cols: [fmt(w), '*'] }, c: [marker, body] };
}

const ALIGN = { center: 'Center', start: 'Left', 'flex-start': 'Left', end: 'Right', 'flex-end': 'Right' };
const VALIGN = { center: 'Center', start: 'Top', 'flex-start': 'Top', end: 'Bottom', 'flex-end': 'Bottom' };

// Where a flex or grid box places its one piece of text. The text also
// aligns inside itself, for when the box gives it a minimum width.
function selfAlign(cs) {
  const d = cs.get('display') || '';
  let along, across;
  if (/grid/.test(d)) {
    const pi = (cs.get('place-items') || '').split(/\s+/);
    [across, along] = [cs.get('align-items') || pi[0], cs.get('justify-items') || pi[1] || pi[0]];
  } else if (/flex/.test(d)) {
    const column = /column/.test(cs.get('flex-direction') || '');
    [across, along] = column ? [cs.get('justify-content'), cs.get('align-items')] : [cs.get('align-items'), cs.get('justify-content')];
  } else return {};
  const a = {};
  if (VALIGN[across] && across !== 'start' && across !== 'flex-start') a.VerticalAlignment = VALIGN[across];
  if (ALIGN[along] && along !== 'start' && along !== 'flex-start') a.HorizontalAlignment = a.TextAlignment = ALIGN[along];
  return a;
}

// Several inset rings (a stamp's inner line): bands from the edge inward,
// each painted by the topmost shadow that reaches it. Null if not rings.
function insetRings(cs, kind) {
  const parse = (v) => (v || 'none') === 'none' ? null : v.split(/,(?![^(]*\))/).map((part) => {
    const m = /^\s*inset\s+0(?:px)?\s+0(?:px)?\s+0(?:px)?\s+([\d.]+)px\s+(.+)$/.exec(part);
    return m ? { spread: +m[1], color: m[2].trim() } : null;
  });
  const L = parse(cs.light['box-shadow']), D = parse(cs.dark['box-shadow']);
  if (!L || L.length < 2 || L.some((x) => !x) || !D || D.length !== L.length || D.some((x) => !x)) return null;
  const stops = [...new Set(L.map((x) => x.spread))].sort((a, b) => a - b);
  const bands = [];
  let from = 0;
  for (const to of stops) {
    const i = L.findIndex((x) => x.spread >= to);
    const key = brushKey(L[i].color, D[i].color, `${kind}.Ring`);
    if (key === undefined) return null;
    bands.push({ key: key ?? 'Vs.Brush.Transparent', width: to - from });
    from = to;
  }
  return bands.some((b) => b.key === 'Vs.Brush.Transparent') ? null : bands;
}

const edgeThickness = (s) => (s.every((x) => x === s[0]) ? fmt(s[0]) : s.map(fmt).join(','));

// box-shadow: inset edges (a ring, a bottom line) are a border; an outer shadow is drawn by
// Avalonia's BoxShadow (WPF has no exact equivalent, so it is left out).
function shadow(cs, kind, a) {
  const v = cs.light['box-shadow'];
  if (!v || v === 'none') return;
  const edge = insetEdges(v.trim());
  if (edge && !a.BorderBrush) {
    const dark = insetEdges((cs.dark['box-shadow'] || '').trim());
    const key = brushKey(edge.color, (dark || edge).color, `${kind}.Border`);
    if (key) { a.BorderBrush = { res: key }; a.BorderThickness = edgeThickness(edge.sides); }
    return;
  }
  if (/inset/.test(v)) return;
  const parts = v.split(/,(?![^(]*\))/).map((p) => {
    const color = /rgba?\([^)]*\)|#[0-9a-f]{3,8}|color-mix\(.*\)/i.exec(p)?.[0];
    const nums = p.replace(color || '', '').trim().split(/\s+/).map((x) => parseFloat(x) || 0);
    const [x, y, blur = 0, spread = 0] = nums;
    return `${fmt(x)} ${fmt(y)} ${fmt(blur)} ${fmt(spread)} ${argbOf(color ? cssColor(color) : null) || '#40000000'}`;
  });
  a.BoxShadow = { av: parts.join(', ') };
}

function hasBox(cs) {
  const bg = cs.get('background-color');
  const border = ['top', 'right', 'bottom', 'left'].some((s) => (px(cs.get(`border-${s}-width`)) ?? 0) > 0 && !/none|hidden/.test(cs.get(`border-${s}-style`) || 'none'));
  const pad = ['top', 'right', 'bottom', 'left'].some((s) => (px(cs.get(`padding-${s}`)) ?? 0) > 0);
  const ring = (cs.get('box-shadow') || 'none') !== 'none';
  const sized = /^inline-(block|flex|grid)$/.test(cs.get('display') || '') && (px(cs.get('width')) ?? px(cs.get('min-width'))) != null;
  return (bg && bg !== 'transparent' && bg !== 'rgba(0,0,0,0)') || border || pad || ring || sized;
}

function sizeProps(cs, isRoot) {
  const a = {};
  const map = { width: 'Width', height: 'Height', 'min-width': 'MinWidth', 'min-height': 'MinHeight', 'max-width': 'MaxWidth', 'max-height': 'MaxHeight' };
  // width: min(560px, 100%) is 560 px in a desktop window.
  const capped = (p) => /^min\(([\d.]+px),\s*100%\)$/.exec(cs.get(p) || '')?.[1];
  for (const [p, k] of Object.entries(map)) {
    const v = px(capped(p) ?? cs.get(p));
    if (v && !(isRoot && (p === 'width' || p === 'max-width') && v > 640)) a[k] = fmt(v);
  }
  // aspect-ratio: a box of known width takes its height from it.
  const ar = /^([\d.]+)\s*\/\s*([\d.]+)$/.exec(cs.get('aspect-ratio') || '');
  if (ar && !a.Height) {
    const w = px(cs.get('width')) ?? px(cs.get('max-width'));
    if (w) a.Height = fmt((w * ar[2]) / ar[1]);
  }
  // A block with a max-width fills up to it; XAML would centre a capped
  // stretch, so the block takes the max-width and sits at the line start.
  if (a.MaxWidth && !a.Width && !/^inline/.test(cs.get('display') || '')) a.Width = a.MaxWidth;
  // width: max-content is as wide as the content: a block that doesn't stretch.
  if (/^(max-content|fit-content)$/.test(cs.get('width') || '') && !/^inline/.test(cs.get('display') || '')) a.HorizontalAlignment = cs.get('margin-left') === 'auto' && cs.get('margin-right') === 'auto' ? 'Center' : 'Left';
  if ((a.Width || a.MaxWidth) && cs.get('margin-left') !== 'auto') a.HorizontalAlignment = 'Left';
  if ((a.Width || a.MaxWidth) && cs.get('margin-left') === 'auto' && cs.get('margin-right') === 'auto') a.HorizontalAlignment = 'Center';
  const ml = px(cs.get('margin-left')), mt = px(cs.get('margin-top')), mr = px(cs.get('margin-right')), mb = px(cs.get('margin-bottom'));
  if (!isRoot && [ml, mt, mr, mb].some((v) => v)) a.Margin = [ml ?? 0, mt ?? 0, mr ?? 0, mb ?? 0].map(fmt).join(',');
  return a;
}

function textBlockProps(cs) {
  const a = {};
  if (/underline/.test(cs.get('text-decoration') || cs.get('text-decoration-line') || '')) a.TextDecorations = 'Underline';
  const lh = lineHeight(cs);
  if (lh) {
    a.LineHeight = lh;
    a.Raise = raise(fontKey(cs.get('font-family')), px(cs.get('font-size')) ?? 16, +lh);
  }
  if ((cs.get('white-space') || 'normal') === 'normal' && cs.get('display') !== 'inline-flex') a.TextWrapping = 'Wrap';
  const ta = cs.get('text-align');
  if (ta === 'center') a.TextAlignment = 'Center';
  if (ta === 'right' || ta === 'end') a.TextAlignment = 'Right';
  return a;
}

function runProps(cs, parentCs, kind) {
  const a = {};
  for (const [k, v] of Object.entries(textProps(cs, {}, kind))) {
    const parent = textProps(parentCs, {}, kind)[k];
    if (JSON.stringify(parent) !== JSON.stringify(v)) a[k] = v;
  }
  const deco = cs.get('text-decoration') || cs.get('text-decoration-line');
  if (deco && /underline/.test(deco)) a.TextDecorations = 'Underline';
  if (cs.get('font-style') === 'italic') a.FontStyle = 'Italic';
  return a;
}

function trimRuns(runs) {
  if (runs.length) runs[0].text = runs[0].text.replace(/^\s+/, '');
  if (runs.length) runs[runs.length - 1].text = runs[runs.length - 1].text.replace(/\s+$/, '');
}

const hasText = (n) => n.t === 'TextBlock' || (n.c || []).some(hasText);

// Text properties set on a panel apply to the TextBlocks inside it.
const prefixText = (a) => Object.fromEntries(Object.entries(a).map(([k, v]) => [`TextElement.${k}`, v]));

// counter-reset / counter-increment: "ln" or "ln 2 x".
function counterSteps(v, dflt) {
  if (!v || v === 'none') return [];
  const w = v.trim().split(/\s+/), out = [];
  for (let i = 0; i < w.length; i++) {
    const name = w[i];
    const by = /^-?\d+$/.test(w[i + 1] || '') ? +w[++i] : dflt;
    out.push([name, by]);
  }
  return out;
}

const describe = (e) => (e.cls.length ? `.${e.cls[0]}` : `<${e.tag}>`);

// ---------- entry point ----------

/**
 * Convert one snippet. Returns { status: 'converted', tree, uses } or
 * { status: 'web-only', reason }.
 */
export function convertSnippet(html, name) {
  const doc = parseHtml(html);
  const roots = elements(doc);
  const conv = new Converter(name);
  resetMotion();
  // Controls can look up other parts of the snippet (a select's listbox).
  conv.find = (test) => {
    const walk = (n) => { for (const c of elements(n)) { if (test(c)) return c; const hit = walk(c); if (hit) return hit; } return null; };
    return walk(doc);
  };
  try {
    const nodes = roots.map((r) => conv.node(r, [], {}, true)).filter(Boolean);
    if (!nodes.length) throw new WebOnly('has nothing to draw');
    // Several top-level elements stack as blocks do in the page, without a gap.
    const tree = nodes.length === 1 ? nodes[0] : { t: 'StackPanel', a: {}, c: nodes };
    return { status: 'converted', tree, uses: [...conv.uses] };
  } catch (e) {
    if (e instanceof WebOnly) return { status: 'web-only', reason: e.message };
    throw e;
  }
}
