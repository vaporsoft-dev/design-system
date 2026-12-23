// Absolute positioning for the XAML snippets. An element with
// position: absolute (or fixed) becomes a child of a vs:Layer panel (see
// platforms/xaml/*/Layer.cs) placed around its containing block, with its
// CSS offsets as attached properties: vs:Layer.Left="50%+21". The panel
// places such children from its edges without giving them room in the flow,
// as the browser does.

import { WebOnly } from './errors.mjs';

const num = (n) => String(Math.round(n * 100) / 100);

/**
 * A CSS length as the panel's offset syntax: "8", "-1", "50%", "50%+21".
 * auto and missing give null. Throws on units the panel doesn't know.
 */
export function offset(v, extraPx = 0) {
  if (v == null || v === 'auto' || v === '') return extraPx ? null : null;
  let pct = 0, px = 0;
  const body = /^calc\((.*)\)$/.exec(v.trim())?.[1] ?? v.trim();
  const terms = body.replace(/\s*([+-])\s*/g, ' $1').trim().split(/\s+/);
  let sign = 1;
  for (const t of terms) {
    if (t === '+' ) { sign = 1; continue; }
    if (t === '-') { sign = -1; continue; }
    const m = /^([+-]?)([\d.]+)(px|%)?$/.exec(t);
    if (!m) throw new WebOnly(`places a box at ${v}, which the layer panel can't read`);
    const n = (m[1] === '-' ? -1 : 1) * sign * parseFloat(m[2]);
    if (m[3] === '%') pct += n; else px += n;
    sign = 1;
  }
  px += extraPx;
  if (!pct) return num(px);
  return px ? `${num(pct)}%${px > 0 ? '+' : ''}${num(px)}` : `${num(pct)}%`;
}

const LAYOUT = ['Margin', 'Width', 'Height', 'MinWidth', 'MinHeight', 'MaxWidth', 'MaxHeight', 'HorizontalAlignment', 'VerticalAlignment',
  'Grid.Row', 'Grid.Column', 'Grid.RowSpan', 'Grid.ColumnSpan', 'ClipToBounds', 'Opacity', 'RenderTransform', 'RenderTransformOrigin', 'Classes'];

export const isPlaced = (cs) => /^(absolute|fixed)$/.test(cs.get('position') || '');
export const isContainer = (cs) => /^(relative|absolute|fixed|sticky)$/.test(cs.get('position') || '');

/**
 * The attached properties that place a positioned element, from its
 * computed style. Its margins move it, as in CSS; a translate by a share
 * of its own size becomes ShiftX and ShiftY. Mutates the node.
 */
export function place(node, cs, shift = {}) {
  const a = node.a;
  const m = (s) => cs.get(`margin-${s}`) === 'auto' ? 0 : parseFloat(cs.get(`margin-${s}`)) || 0;
  const side = (s) => cs.get(s);
  const out = {};
  const L = side('left'), R = side('right'), T = side('top'), B = side('bottom');
  if (L != null && L !== 'auto') out.Left = offset(L, m('left'));
  if (R != null && R !== 'auto') out.Right = offset(R, m('right'));
  if (T != null && T !== 'auto') out.Top = offset(T, m('top'));
  if (B != null && B !== 'auto') out.Bottom = offset(B, m('bottom'));
  // Neither side set: the box stays where the flow would have put it, which
  // for these snippets is the start of the containing block.
  if (out.Left == null && out.Right == null) out.Left = num(m('left'));
  if (out.Top == null && out.Bottom == null) out.Top = num(m('top'));
  for (const [p, k, own] of [['width', 'BoxWidth', 'Width'], ['height', 'BoxHeight', 'Height']]) {
    const v = cs.get(p);
    if (v && /%|calc/.test(v)) {
      if (v === '100%') { out[p === 'width' ? 'Left' : 'Top'] ??= '0'; out[p === 'width' ? 'Right' : 'Bottom'] ??= '0'; }
      else out[k] = offset(v);
      delete a[own];
    }
  }
  if (shift.x) out.ShiftX = shift.x;
  if (shift.y) out.ShiftY = shift.y;
  delete a.Margin;
  delete a.HorizontalAlignment;
  delete a.VerticalAlignment;
  for (const [k, v] of Object.entries(out)) if (v != null) a[`vs:Layer.${k}`] = v;
  // Keep the order the browser paints in: z-index sorts within the layer.
  node.z = parseInt(cs.get('z-index'), 10) || 0;
  return node;
}

/**
 * Put a box in a layer with what is painted under it (background layers)
 * and over it (positioned children). The layer takes the box's place in
 * its parent; offsets count from the inside of the box's border, as CSS
 * counts from the padding box.
 */
export function wrap(node, { under = [], over = [] }) {
  if (!under.length && !over.length) return node;
  const layer = { t: 'vs:Layer', a: {}, c: [] };
  for (const k of LAYOUT) if (node.a[k] != null && !(k === 'Classes')) { layer.a[k] = node.a[k]; delete node.a[k]; }
  for (const k of Object.keys(node.a)) if (k.startsWith('vs:Layer.')) { layer.a[k] = node.a[k]; delete node.a[k]; }
  if (node.z != null) { layer.z = node.z; delete node.z; }
  // The box itself fills the layer; a fixed size moves to the layer with it.
  const bt = node.t === 'Border' ? borderSides(node.a.BorderThickness) : [0, 0, 0, 0];
  const shiftIn = (child) => {
    const [l, t, r, b] = bt;
    const add = (k, by) => {
      const key = `vs:Layer.${k}`;
      if (child.a[key] == null || !by) return;
      const m = /^(-?[\d.]+%)?([+-]?[\d.]+)?$/.exec(child.a[key]);
      const pct = m?.[1] ?? '', px = parseFloat(m?.[2] ?? '0') + by;
      child.a[key] = pct ? (px ? `${pct}${px > 0 ? '+' : ''}${num(px)}` : pct) : num(px);
    };
    add('Left', l); add('Top', t); add('Right', r); add('Bottom', b);
    return child;
  };
  const sorted = [...over].map(shiftIn).sort((x, y) => (x.z ?? 0) - (y.z ?? 0));
  const below = sorted.filter((k) => (k.z ?? 0) < 0);
  const above = sorted.filter((k) => (k.z ?? 0) >= 0);
  layer.c = [...under.map((u) => (u.onBorder ? u : shiftIn(u))), ...below, node, ...above];
  for (const k of layer.c) delete k.onBorder;
  for (const k of layer.c) delete k.z;
  return layer;
}

function borderSides(t) {
  if (!t) return [0, 0, 0, 0];
  const p = String(t).split(',').map(Number);
  if (p.length === 1) return [p[0], p[0], p[0], p[0]];
  if (p.length === 2) return [p[0], p[1], p[0], p[1]];
  return p; // left, top, right, bottom
}

/** A filler that covers the layer inside its border (a background layer). */
export const cover = (node, extra = {}) => {
  node.a = { 'vs:Layer.Left': '0', 'vs:Layer.Top': '0', 'vs:Layer.Right': '0', 'vs:Layer.Bottom': '0', ...extra, ...node.a };
  return node;
};

/** A box that keeps an aspect ratio (width / height) at whatever width its parent gives it. */
export function ratio(node, r) {
  const layer = node.t === 'vs:Layer' && node.a.Ratio == null ? node : wrapAll(node);
  layer.a.Ratio = num(r);
  return layer;
}

function wrapAll(node) {
  const layer = { t: 'vs:Layer', a: {}, c: [node] };
  for (const k of LAYOUT) if (node.a[k] != null) { layer.a[k] = node.a[k]; delete node.a[k]; }
  for (const k of Object.keys(node.a)) if (k.startsWith('vs:Layer.')) { layer.a[k] = node.a[k]; delete node.a[k]; }
  for (const k of ['mask', 'anim', 'placed', 'pending']) if (node[k]) { layer[k] = node[k]; delete node[k]; }
  return layer;
}
