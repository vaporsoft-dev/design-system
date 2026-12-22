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

import { parseHtml, classes, elements } from './html.mjs';
import { computed, insetEdges, pseudoElements, px, color as cssColor } from './css.mjs';
import { brushKey, fontKey, fontWeight, argbOf } from './resources.mjs';
import { matchControl } from './controls.mjs';
import { findIcon } from './icon-match.mjs';
import { flatten, parseSvg, toXamlPath, fmt as svgFmt } from './svg.mjs';
import { WebOnly } from './errors.mjs';

export { WebOnly };


const BLOCK = new Set(['block', 'flex', 'grid', 'list-item', 'table', 'flow-root']);
const fmt = (n) => String(Math.round(n * 100) / 100);
const res = (key) => (key ? { res: key } : undefined);

// ---------- computed styles ----------

// Snippets sit in a page body, so the body's type and colour apply to them.
const PAGE = [{ tag: 'html', cls: [] }, { tag: 'body', cls: [] }];

// Browser defaults for elements the CSS doesn't give a display.
const BLOCK_TAGS = new Set(['div', 'p', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'ul', 'ol', 'nav', 'section', 'header', 'footer', 'article', 'aside', 'main', 'figure', 'figcaption', 'dl', 'dt', 'dd', 'form', 'fieldset', 'blockquote', 'pre', 'hr', 'details', 'summary']);
const defaultDisplay = (tag) => (tag === 'li' ? 'list-item' : BLOCK_TAGS.has(tag) ? 'block' : 'inline');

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

function unsupported(cs, isRoot) {
  const L = cs.light;
  if (!isRoot && /^(absolute|fixed|sticky)$/.test(L.position || '')) return `uses position: ${L.position}`;
  if (L.animation && !/^none\b/.test(L.animation)) return 'is animated';
  if (L['animation-name'] && L['animation-name'] !== 'none') return 'is animated';
  if (!isRoot && L.transform && L.transform !== 'none') return 'uses a CSS transform';
  for (const p of ['background', 'background-image']) if (L[p] && /gradient|url\(/.test(L[p])) return 'uses a background image or gradient';
  if (L['clip-path'] && L['clip-path'] !== 'none') return 'uses clip-path';
  if (L.mask || L['mask-image']) return 'uses a mask';
  if (L['backdrop-filter']) return 'uses a backdrop filter';
  return null;
}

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
  }

  node(n, path, inherited, isRoot = false, sib = {}) {
    if (n.tag === '#text') return null;
    const entry = { tag: n.tag, cls: classes(n), attrs: n.attrs, style: n.attrs.style, ...sib };
    const here = [...path, entry];

    if (n.tag === 'svg') {
      const cs = styleOf(here);
      if (cs.get('display') === 'none') return null;
      return findIcon(n.source, cs) ?? drawing(n.source, here, cs, entry);
    }
    const control = matchControl(n, here, this);
    if (control) return control;

    const cs = styleOf(here);
    if (cs.get('display') === 'none') return null;
    const why = unsupported(cs, isRoot);
    if (why) throw new WebOnly(`${describe(entry)} ${why}`);
    const gen = this.generated(here, cs, entry);
    if (['input', 'textarea', 'select', 'button', 'canvas', 'video', 'img', 'iframe', 'table'].includes(n.tag))
      throw new WebOnly(`${describe(entry)} has no XAML mapping yet`);

    const kind = entry.cls[0] || n.tag;
    const textHere = textProps(cs, inherited, kind);
    const childInherited = { ...inherited };
    for (const [k, v] of Object.entries(textHere)) childInherited[k] = JSON.stringify(v);

    const items = this.items(n, here, cs, childInherited, gen);
    const box = this.box(cs, kind, isRoot);
    if (n.tag === 'li' && cs.get('display') === 'list-item') return listItem(this.content(n, here, cs, box, items, textHere), cs, sib.index ?? 0);
    return this.content(n, here, cs, box, items, textHere);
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
      if (/absolute|fixed/.test(p.get('position') || '')) throw new WebOnly(why(`places a ::${which} with position: ${p.get('position')}`));
      const off = unsupported(p, false);
      if (off) throw new WebOnly(why(`has a ::${which} that ${off}`));
      const text = /^(["'])(.*)\1$/.exec(content.trim());
      if (!text) throw new WebOnly(why(`fills a ::${which} with ${content}`));
      if (['top', 'right', 'bottom', 'left'].some((sd) => /dotted|dashed|double/.test(p.get(`border-${sd}-style`) || ''))) throw new WebOnly(why(`draws a dotted or dashed ::${which}`));
      if (text[2]) {
        if (hasBox(p)) throw new WebOnly(why(`draws ::${which} text in a box`));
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
          out.push({ node: { t: 'StackPanel', a: { Orientation: 'Horizontal' }, c }, cs: null, lead, trail });
        } else if (runs.some((r) => r.text)) out.push({ text: true, runs, a: textBlockProps(parentCs), lead, trail });
      }
      runs = null;
    };
    const flex = /flex|grid/.test(parentCs.get('display') || '');
    const els = elements(n);
    const entries = new Map();
    els.forEach((c, i) => {
      const sameType = els.filter((e) => e.tag === c.tag);
      entries.set(c, { tag: c.tag, cls: classes(c), attrs: c.attrs, style: c.attrs.style, index: i, count: els.length, typeIndex: sameType.indexOf(c), typeCount: sameType.length, prev: i ? entries.get(els[i - 1]) : null });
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
      if (x) out.push({ node: x, cs, entry });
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
    // The outermost element may turn a little (a stamp): a rotation only.
    const turn = isRoot && /^rotate\((-?[\d.]+)deg\)$/.exec((cs.get('transform') || '').trim());
    if (turn) {
      const rad = (+turn[1] * Math.PI) / 180, c = fmt(Math.cos(rad)), sn = fmt(Math.sin(rad)), nsn = fmt(-Math.sin(rad));
      a.RenderTransform = { av: `rotate(${turn[1]}deg)`, wpf: `${c},${sn},${nsn},${c},0,0` };
      a.RenderTransformOrigin = { wpf: '0.5,0.5', av: null };
    }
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

    if (/grid/.test(display)) return this.grid(cs, items);
    items = items.filter((it) => !it.node?.empty);

    // Inline-level boxes in a block, or a wrapping flex line, flow and wrap.
    const inlineBoxes = !isFlex && items.length > 1 && items.every((it) => it.cs && /^inline/.test(it.cs.get('display')));
    // Text beside inline boxes (a gutter, then the line) shares one line.
    const inlineMix = !isFlex && !inlineBoxes && items.length > 1 && items.some((it) => it.text) && items.every((it) => it.text || (it.cs && /^inline/.test(it.cs.get('display'))));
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

  grid(cs, items) {
    const cols = (cs.get('grid-template-columns') || 'none').trim();
    let n = 1;
    let tracks = ['*'];
    const rep = /^repeat\((\d+),\s*(?:minmax\([^)]*\)|1fr)\)$/.exec(cols);
    const track = (p) => {
      if (/^(auto|max-content|min-content)$/.test(p)) return 'Auto';
      const fr = /^(?:minmax\(0,\s*)?([\d.]+)fr\)?$/.exec(p);
      if (fr) return `${+fr[1] === 1 ? '' : +fr[1]}*`;
      return px(p) != null ? fmt(px(p)) : null;
    };
    if (rep) { n = +rep[1]; tracks = Array(n).fill('*'); }
    else if (cols !== 'none') {
      const parts = cols.split(/\s+(?![^(]*\))/);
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
const SVG_PAINT = ['fill', 'stroke', 'stroke-width', 'stroke-linecap', 'stroke-linejoin', 'stroke-opacity', 'fill-opacity'];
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
      return flatten(svg, { raw: true, css });
    } catch (e) {
      throw new WebOnly(/text/.test(e.message) ? 'draws SVG text' : `draws an SVG the XAML can't match (${e.message})`);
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
  if (!pct('height')) a.Height = fmt(h);
  if (svg.attrs['aria-label']) a['AutomationProperties.Name'] = svg.attrs['aria-label'];
  return { t: 'Viewbox', a, c: [{ t: 'Canvas', a: { Width: svgFmt(L.width), Height: svgFmt(L.height) }, c: paths }] };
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
  if (lh) marker.a.LineHeight = lh;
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
  for (const [p, k] of Object.entries(map)) {
    const v = px(cs.get(p));
    if (v && !(isRoot && (p === 'width' || p === 'max-width') && v > 640)) a[k] = fmt(v);
  }
  // A block with a max-width fills up to it; XAML would centre a capped
  // stretch, so the block takes the max-width and sits at the line start.
  if (a.MaxWidth && !a.Width && !/^inline/.test(cs.get('display') || '')) a.Width = a.MaxWidth;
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
  if (lh) a.LineHeight = lh;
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
