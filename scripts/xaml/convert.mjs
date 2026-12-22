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
import { computed, pseudoElements, px, color as cssColor } from './css.mjs';
import { brushKey, fontKey, fontWeight, argbOf } from './resources.mjs';
import { matchControl } from './controls.mjs';
import { findIcon } from './icon-match.mjs';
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
  for (const s of [light, dark]) s.display ??= defaultDisplay(tag);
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
      const icon = findIcon(n.source, styleOf(here));
      if (!icon) throw new WebOnly('draws an inline SVG that is not in the icon set');
      return icon;
    }
    const control = matchControl(n, here, this);
    if (control) return control;

    const cs = styleOf(here);
    if (cs.get('display') === 'none') return null;
    const why = unsupported(cs, isRoot);
    if (why) throw new WebOnly(`${describe(entry)} ${why}`);
    if (pseudoElements(here).length) throw new WebOnly(`${describe(entry)} draws generated content (::before or ::after)`);
    if (['input', 'textarea', 'select', 'button', 'canvas', 'video', 'img', 'iframe', 'table'].includes(n.tag))
      throw new WebOnly(`${describe(entry)} has no XAML mapping yet`);

    const kind = entry.cls[0] || n.tag;
    const textHere = textProps(cs, inherited, kind);
    const childInherited = { ...inherited };
    for (const [k, v] of Object.entries(textHere)) childInherited[k] = JSON.stringify(v);

    const items = this.items(n, here, cs, childInherited);
    const box = this.box(cs, kind, isRoot);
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

  // Children grouped into flow items: blocks, and runs of inline text.
  items(n, path, parentCs, inherited) {
    const out = [];
    let runs = null;
    const flushRuns = () => {
      if (runs) {
        trimRuns(runs);
        if (runs.some((r) => r.text)) out.push({ text: true, runs, a: textBlockProps(parentCs) });
      }
      runs = null;
    };
    const flex = /flex|grid/.test(parentCs.get('display') || '');
    const els = elements(n);
    const entries = new Map();
    els.forEach((c, i) => entries.set(c, { tag: c.tag, cls: classes(c), attrs: c.attrs, style: c.attrs.style, index: i, count: els.length, prev: i ? entries.get(els[i - 1]) : null }));
    for (const c of n.children) {
      if (c.tag === '#text') {
        const t = collapse(c.text);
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
        (runs ??= []).push({ text: transformText(collapse(c.children.map((x) => x.text || '').join('')), cs), a: runProps(cs, parentCs, entry.cls[0] || c.tag) });
        continue;
      }
      flushRuns();
      const { index, count, prev } = entry;
      const x = this.node(c, path, inherited, false, { index, count, prev });
      if (x) out.push({ node: x, cs, entry });
    }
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
    const r = px(cs.get('border-radius'));
    if (r) a.CornerRadius = fmt(r);
    const p = thickness(cs, 'padding');
    if (p) a.Padding = p;
    Object.assign(a, sizeProps(cs, isRoot));
    if (/^inline/.test(cs.get('display') || '')) a.HorizontalAlignment = 'Left';
    const op = parseFloat(cs.get('opacity'));
    if (op < 1) a.Opacity = fmt(op);
    if (cs.get('overflow') === 'hidden') a.ClipToBounds = 'True';
    return Object.keys(a).length ? { t: 'Border', a, c: [] } : null;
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

    // Inline-level boxes in a block, or a wrapping flex line, flow and wrap.
    const inlineBoxes = !isFlex && items.length > 1 && items.every((it) => it.cs && /^inline/.test(it.cs.get('display')));
    if (inlineBoxes || (isFlex && dir === 'Horizontal' && cs.get('flex-wrap') === 'wrap')) {
      const kids = items.map((it) => (it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node));
      // Between inline boxes the browser draws the space character.
      const space = inlineBoxes ? Math.round((px(cs.get('font-size')) ?? 16) * 0.27) : gap;
      const rowGap = px(cs.get('row-gap') ?? cs.get('gap')?.split(/\s+/)[0]) ?? (inlineBoxes ? 0 : gap);
      if (align === 'center') for (const k of kids) k.a.VerticalAlignment = 'Center';
      return { t: 'WrapPanel', a: { Orientation: 'Horizontal' }, gap: { Horizontal: space, Vertical: rowGap }, c: kids };
    }

    const kids = items.map((it) => (it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node));
    if (dir === 'Horizontal' && align === 'center') for (const k of kids) k.a.VerticalAlignment = 'Center';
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
        if (autoLeft[i] || (spread && i > 0)) tracks.push('*');
        placed.push([k, tracks.length]);
        tracks.push(grows[i] ? (grows[i] === 1 ? '*' : `${fmt(grows[i])}*`) : 'Auto');
      });
      for (const [k, i] of placed) k.a[dir === 'Horizontal' ? 'Grid.Column' : 'Grid.Row'] = String(i);
      return { t: 'Grid', a: {}, tracks: { [dir === 'Horizontal' ? 'cols' : 'rows']: tracks }, gap: { [dir]: gap }, c: kids };
    }
    const a = {};
    if (dir === 'Horizontal') a.Orientation = 'Horizontal';
    if (isFlex && justify === 'center') a.HorizontalAlignment = 'Center';
    if (/^inline/.test(display)) a.HorizontalAlignment ??= 'Left';
    return { t: 'StackPanel', a, gap: gap ? { [dir]: gap } : null, c: kids };
  }

  grid(cs, items) {
    const cols = (cs.get('grid-template-columns') || 'none').trim();
    let n = 1;
    let tracks = ['*'];
    const rep = /^repeat\((\d+),\s*(?:minmax\([^)]*\)|1fr)\)$/.exec(cols);
    if (rep) { n = +rep[1]; tracks = Array(n).fill('*'); }
    else if (cols !== 'none') {
      const parts = cols.split(/\s+(?![^(]*\))/);
      tracks = parts.map((p) => (p === 'auto' || p === 'max-content' || p === 'min-content' ? 'Auto' : /fr$/.test(p) ? `${parseFloat(p) === 1 ? '' : parseFloat(p)}*` : px(p) != null ? fmt(px(p)) : null));
      if (tracks.some((t) => t == null)) throw new WebOnly(`a grid uses columns the XAML can't match (${cols})`);
      n = tracks.length;
    }
    const kids = items.map((it) => (it.text ? { t: 'TextBlock', a: { ...it.a }, runs: it.runs } : it.node));
    // Auto-placement, with grid-column spans (1 / -1, span 2).
    let row = 0, col = 0;
    kids.forEach((k, i) => {
      const gc = items[i].cs?.get('grid-column') || '';
      let span = 1;
      const full = /^1\s*\/\s*-1$/.exec(gc.trim());
      const sp = /span\s+(\d+)/.exec(gc);
      if (full) span = n;
      else if (sp) span = Math.min(n, +sp[1]);
      if (col + span > n) { row++; col = 0; }
      if (full) col = 0;
      if (n > 1) k.a['Grid.Column'] = String(col);
      if (span > 1) k.a['Grid.ColumnSpan'] = String(span);
      k.a['Grid.Row'] = String(row);
      col += span;
      if (col >= n) { row++; col = 0; }
    });
    const rows = Math.max(1, row + (col > 0 ? 1 : 0));
    if (rows === 1) for (const k of kids) delete k.a['Grid.Row'];
    const pi = (cs.get('place-items') || '').split(/\s+/);
    if ((cs.get('align-items') || pi[0]) === 'center') for (const k of kids) k.a.VerticalAlignment = 'Center';
    if ((cs.get('justify-items') || pi[1] || pi[0]) === 'center') for (const k of kids) k.a.HorizontalAlignment = 'Center';
    const gapParts = (cs.get('gap') || '0').split(/\s+/);
    const rowGap = px(cs.get('row-gap') ?? gapParts[0]) ?? 0;
    const colGap = px(cs.get('column-gap') ?? gapParts[1] ?? gapParts[0]) ?? 0;
    return { t: 'Grid', a: {}, tracks: { cols: n > 1 ? tracks : null, rows: rows > 1 ? Array(rows).fill('Auto') : null }, gap: { Horizontal: colGap, Vertical: rowGap }, c: kids };
  }
}

// Where a lone text item sits inside a flex or grid box.
function selfAlign(cs) {
  const d = cs.get('display') || '';
  const a = {};
  if (/grid/.test(d)) {
    const pi = (cs.get('place-items') || '').split(/\s+/);
    const al = cs.get('align-items') || pi[0], ju = cs.get('justify-items') || pi[1] || pi[0];
    if (al === 'center') a.VerticalAlignment = 'Center';
    if (ju === 'center') a.HorizontalAlignment = 'Center';
  } else if (/flex/.test(d)) {
    const column = /column/.test(cs.get('flex-direction') || '');
    const al = cs.get('align-items'), ju = cs.get('justify-content');
    if (al === 'center') a[column ? 'HorizontalAlignment' : 'VerticalAlignment'] = 'Center';
    if (ju === 'center') a[column ? 'VerticalAlignment' : 'HorizontalAlignment'] = 'Center';
  }
  return a;
}

// box-shadow: an inset ring is a border; an outer shadow is drawn by
// Avalonia's BoxShadow (WPF has no exact equivalent, so it is left out).
function shadow(cs, kind, a) {
  const v = cs.light['box-shadow'];
  if (!v || v === 'none') return;
  const ring = /^inset\s+0(?:px)?\s+0(?:px)?\s+0(?:px)?\s+([\d.]+)px\s+(.+)$/.exec(v.trim());
  if (ring && !a.BorderBrush) {
    const dark = /^inset\s+0(?:px)?\s+0(?:px)?\s+0(?:px)?\s+[\d.]+px\s+(.+)$/.exec((cs.dark['box-shadow'] || '').trim());
    const key = brushKey(ring[2], dark ? dark[1] : ring[2], `${kind}.Border`);
    if (key) { a.BorderBrush = { res: key }; a.BorderThickness = ring[1]; }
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
  return (bg && bg !== 'transparent' && bg !== 'rgba(0,0,0,0)') || border || pad || ring;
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
