// Background images and patterned borders for the XAML snippets.
//
// Every CSS background layer becomes a filler in the element's vs:Layer
// (layer.mjs), under its content: a gradient fills a box of the layer's size
// and position, and a small repeating layer (a dot grid, a ruled line, a
// checkerboard, a dashed edge) becomes a tiled DrawingBrush. The brushes
// are resources with a light and a dark version, written next to the
// colours (generate.mjs), so they follow the theme like everything else.

import { color, px } from './css.mjs';
import { argbOf, paintKey } from './resources.mjs';
import { WebOnly } from './errors.mjs';
import { offset } from './layer.mjs';

const num = (n) => String(Math.round(n * 1000) / 1000);
const split = (s) => {
  const out = [];
  let depth = 0, cur = '';
  for (const ch of s) {
    if (ch === '(') depth++;
    if (ch === ')') depth--;
    if (depth === 0 && ch === ',') { out.push(cur.trim()); cur = ''; continue; }
    cur += ch;
  }
  if (cur.trim()) out.push(cur.trim());
  return out;
};
const words = (s) => s.split(/\s+(?![^(]*\))/).filter(Boolean);

// ---------- gradients ----------

// Colour stops: [{ argb, at }] with at in px or a share (0..1), CSS rules for
// missing positions: first 0, last 100%, the rest spread evenly.
function stops(list, theme, length) {
  const raw = [];
  for (const s of list) {
    const w = words(s);
    const c = color(w[0], theme);
    if (!c) throw new WebOnly(`paints a gradient with a colour the XAML can't match (${w[0]})`);
    const pos = w.slice(1).map((p) => (p.endsWith('%') ? parseFloat(p) / 100 : px(p) != null ? px(p) / length : NaN));
    if (pos.some((p) => !Number.isFinite(p))) throw new WebOnly(`paints a gradient stop the XAML can't place (${s})`);
    if (!pos.length) raw.push({ c, at: null });
    for (const at of pos) raw.push({ c, at });
  }
  if (raw[0].at == null) raw[0].at = 0;
  if (raw.at(-1).at == null) raw.at(-1).at = 1;
  for (let i = 1; i < raw.length; i++) {
    if (raw[i].at != null) { raw[i].at = Math.max(raw[i].at, raw[i - 1].at); continue; }
    let j = i;
    while (raw[j].at == null) j++;
    const from = raw[i - 1].at, step = (raw[j].at - from) / (j - i + 1);
    for (let k = i; k < j; k++) raw[k].at = from + step * (k - i + 1);
  }
  return raw.map((s) => ({ argb: argbOf(s.c), at: s.at }));
}

const SIDES = { top: 0, right: 90, bottom: 180, left: 270 };
function angleOf(first) {
  const deg = /^(-?[\d.]+)deg$/.exec(first);
  if (deg) return +deg[1];
  const to = /^to\s+(\w+)(?:\s+(\w+))?$/.exec(first);
  if (to) {
    if (!to[2]) return SIDES[to[1]];
    const v = to[1] === 'top' || to[2] === 'top' ? 'top' : 'bottom', h = to[1] === 'left' || to[2] === 'left' ? 'left' : 'right';
    return { 'top-right': 45, 'bottom-right': 135, 'bottom-left': 225, 'top-left': 315 }[`${v}-${h}`];
  }
  return null;
}

// One background layer -> { image, w, h, x, y, tiled } in one theme.
function parseLayer(image, size, pos, repeat, theme, box) {
  const m = /^(repeating-)?(linear|radial|conic)-gradient\((.*)\)$/.exec(image.trim());
  if (!m) throw new WebOnly(`uses a background image (${image.slice(0, 40)})`);
  const [, rep, kind, body] = m;
  const args = split(body);
  // Size: auto fills the box; px or % otherwise.
  const sz = words(size === 'auto' ? 'auto auto' : size);
  const dim = (v, of) => (v === 'auto' || v === 'cover' || v === 'contain' ? { full: true } : v.endsWith('%') ? { pct: parseFloat(v) } : px(v) != null ? { px: px(v), of } : null);
  const w = dim(sz[0], 'w'), h = dim(sz[1] ?? sz[0], 'h');
  if (!w || !h) throw new WebOnly(`sizes a background the XAML can't match (${size})`);
  const p = words(pos.replace(/\bcenter\b/g, '50%').replace(/\bleft\b|\btop\b/g, '0%').replace(/\bright\b|\bbottom\b/g, '100%'));
  if (p.length === 1) p.push('50%');
  const tiled = !/no-repeat/.test(repeat) && (w.px != null || h.px != null);
  const out = { kind, repeating: !!rep, w, h, x: p[0], y: p[1], tiled, theme };
  if (kind === 'linear') {
    const ang = angleOf(args[0]);
    out.angle = ang ?? 180;
    out.stops = args.slice(ang == null ? 0 : 1);
  } else if (kind === 'radial') {
    const shape = /^(circle|ellipse|closest-side|closest-corner|farthest-side|farthest-corner|at\s)/.test(args[0]) ? args[0] : null;
    out.shape = shape || '';
    out.stops = args.slice(shape ? 1 : 0);
  } else {
    out.stops = args;
  }
  return out;
}

// A tile's shapes for a hard-edged layer (every stop pair meets): rects and
// ellipses in tile coordinates, each with its colour.
function tileShapes(L, tw, th) {
  const shapes = [];
  const hard = (list, length) => {
    const s = stops(list, L.theme, length);
    const bands = [];
    for (let i = 0; i < s.length; i++) {
      const from = s[i].at, to = s[i + 1]?.at ?? 1;
      if (i + 1 < s.length && s[i + 1].argb !== s[i].argb && s[i + 1].at > s[i].at) throw new WebOnly('repeats a soft gradient');
      if (to > from) bands.push({ argb: s[i].argb, from, to });
    }
    if (s[0].at > 0) bands.unshift({ argb: s[0].argb, from: 0, to: s[0].at });
    return bands.filter((b) => !b.argb.startsWith('#00'));
  };
  if (L.kind === 'linear') {
    const vertical = L.angle % 180 === 0;
    if (L.angle % 90) throw new WebOnly('repeats a slanted gradient');
    const len = vertical ? th : tw;
    for (const b of hard(L.stops, len)) {
      let a = b.from * len, z = b.to * len;
      if (L.angle === 0 || L.angle === 270) [a, z] = [len - z, len - a];
      shapes.push(vertical ? { rect: [0, a, tw, z - a], argb: b.argb } : { rect: [a, 0, z - a, th], argb: b.argb });
    }
  } else if (L.kind === 'radial') {
    if (L.shape && !/^(circle|ellipse)?$/.test(L.shape)) throw new WebOnly(`repeats a radial gradient the XAML can't match (${L.shape})`);
    // Rings from the tile centre out; the browser measures px stops along x.
    const bands = hard(L.stops, Math.hypot(tw, th) / 2);
    const R = Math.hypot(tw, th) / 2;
    for (const b of bands.reverse()) shapes.push({ ellipse: [tw / 2, th / 2, b.to * R, b.to * R], argb: b.argb });
    // Inner bands drawn last; a band that doesn't start at the centre would need a ring.
    if (bands.some((b) => b.from > 0 && bands.indexOf(b) !== bands.length - 1)) throw new WebOnly('repeats radial rings');
  } else {
    // A checkerboard: repeating-conic-gradient(a 0 25%, b 0 50%).
    const s = stops(L.stops, L.theme, 1);
    if (s.length !== 4 || Math.abs(s[1].at - 0.25) > 0.001 || Math.abs(s[3].at - 0.5) > 0.001) throw new WebOnly('repeats a conic gradient other than a checkerboard');
    const [a, b] = [s[0].argb, s[2].argb];
    // Clockwise from the top: top-right, bottom-right, bottom-left, top-left.
    shapes.push({ rect: [tw / 2, 0, tw / 2, th / 2], argb: a }, { rect: [tw / 2, th / 2, tw / 2, th / 2], argb: b },
      { rect: [0, th / 2, tw / 2, th / 2], argb: a }, { rect: [0, 0, tw / 2, th / 2], argb: b });
  }
  return shapes;
}

// A gradient that fills its box: a brush spec.
function fillSpec(L) {
  if (L.kind === 'linear') {
    if (L.repeating) throw new WebOnly('repeats a gradient across a box of no fixed size');
    // The CSS gradient line, in the box's own share coordinates.
    const r = (L.angle * Math.PI) / 180, dx = Math.sin(r) / 2, dy = -Math.cos(r) / 2;
    const s = stops(L.stops, L.theme, 1);
    return { kind: 'linear', start: [0.5 - dx, 0.5 - dy], end: [0.5 + dx, 0.5 + dy], stops: s };
  }
  if (L.kind === 'radial') {
    const at = /\bat\s+([\d.]+)%\s+([\d.]+)%/.exec(L.shape);
    const c = at ? [at[1] / 100, at[2] / 100] : [0.5, 0.5];
    // closest-side of a centred ellipse reaches the box's edges: 50% each way.
    if (!/closest-side|^$|^ellipse$/.test(L.shape.replace(/\s*at\s.*/, '')) || at) throw new WebOnly(`paints a radial gradient the XAML can't match (${L.shape})`);
    return { kind: 'radial', center: c, radius: [0.5, 0.5], stops: stops(L.stops, L.theme, 1) };
  }
  throw new WebOnly('paints a conic gradient across a whole box');
}

const solid = (spec) => spec.kind === 'linear' && spec.stops.every((s) => s.argb === spec.stops[0].argb) ? spec.stops[0].argb : null;

/**
 * The background layers of an element, as fillers for its vs:Layer, bottom
 * first, or [] when it has none. cs is the converter's light/dark style.
 */
export function backgroundLayers(cs, kind) {
  const read = (theme) => {
    const S = cs[theme];
    const img = S['background-image'];
    if (!img || img === 'none') return [];
    const imgs = split(img), sizes = split(S['background-size'] || 'auto'), poss = split(S['background-position'] || '0% 0%'), reps = split(S['background-repeat'] || 'repeat');
    return imgs.map((im, i) => (im === 'none' ? null : parseLayer(im, sizes[i % sizes.length], poss[i % poss.length], reps[i % reps.length], theme))).filter(Boolean);
  };
  const L = read('light'), D = read('dark');
  if (!L.length) return [];
  if (L.length !== D.length) throw new WebOnly('has background layers that differ between the themes');
  const out = [];
  // CSS lists the top layer first; the layer panel paints in order.
  for (let i = L.length - 1; i >= 0; i--) {
    const l = L[i], d = D[i];
    const node = { t: 'Border', a: {}, c: [] };
    if (l.tiled) {
      const tw = l.w.px ?? 8, th = l.h.px ?? 8;
      const tile = (x) => ({ kind: 'tile', w: tw, h: th, x: px(l.x) ?? 0, y: px(l.y) ?? 0, shapes: tileShapes(x, tw, th) });
      node.a.Background = { res: paintKey(tile(l), tile(d), `${kind}.Pattern`) };
      Object.assign(node.a, { 'vs:Layer.Left': '0', 'vs:Layer.Top': '0', 'vs:Layer.Right': '0', 'vs:Layer.Bottom': '0' });
    } else {
      const sl = fillSpec(l), sd = fillSpec(d);
      const one = solid(sl);
      if (one && solid(sd)) {
        const key = paintKey({ kind: 'solid', argb: one }, { kind: 'solid', argb: solid(sd) }, `${kind}.Layer`);
        node.a.Background = { res: key };
      } else node.a.Background = { res: paintKey(sl, sd, `${kind}.Gradient`) };
      // Size and place: a share of the box, or pixels; a percentage position
      // lines the layer's own point up with the box's, as CSS does.
      const along = (d, pos, k, start, shift) => {
        if (d.full) { node.a[`vs:Layer.${start}`] = '0'; node.a[`vs:Layer.${start === 'Left' ? 'Right' : 'Bottom'}`] = '0'; return; }
        if (d.pct != null) node.a[`vs:Layer.Box${k}`] = `${num(d.pct)}%`;
        else node.a[k] = num(d.px);
        if (pos.endsWith('%')) {
          node.a[`vs:Layer.${start}`] = pos;
          if (parseFloat(pos)) node.a[`vs:Layer.${shift}`] = `-${pos}`;
        } else node.a[`vs:Layer.${start}`] = offset(pos);
      };
      along(l.w, l.x, 'Width', 'Left', 'ShiftX');
      along(l.h, l.y, 'Height', 'Top', 'ShiftY');
    }
    out.push(node);
  }
  return out;
}

// ---------- dashed and dotted borders ----------

/**
 * Sides drawn dashed or dotted, as fillers along the box's edges with a
 * tiled brush. The Border keeps their width (as a transparent border) so the
 * layout stays the same. Returns [] when every side is solid.
 */
export function patternedEdges(cs, kind, brushKeyOf) {
  const out = [];
  for (const side of ['top', 'right', 'bottom', 'left']) {
    const style = cs.get(`border-${side}-style`);
    if (!/^(dashed|dotted)$/.test(style || '')) continue;
    const w = px(cs.get(`border-${side}-width`)) ?? 0;
    if (!w) continue;
    const across = side === 'top' || side === 'bottom';
    // Chrome's dashes are three widths long with three-width gaps (at least
    // 3 px each); dots are one width with one-width gaps.
    const dash = style === 'dotted' ? w : Math.max(3, 3 * w), gap = dash;
    const tile = (theme) => {
      const c = argbOf(color(cs[theme][`border-${side}-color`], theme));
      if (!c) throw new WebOnly(`draws a ${style} border in a colour the XAML can't match`);
      return { kind: 'tile', w: across ? dash + gap : w, h: across ? w : dash + gap, x: 0, y: 0, shapes: [{ rect: across ? [0, 0, dash, w] : [0, 0, w, dash], argb: c }] };
    };
    const node = { t: 'Border', a: { Background: { res: paintKey(tile('light'), tile('dark'), `${kind}.Edge`) } }, c: [] };
    const a = node.a;
    if (across) Object.assign(a, { 'vs:Layer.Left': '0', 'vs:Layer.Right': '0', Height: num(w) });
    else Object.assign(a, { 'vs:Layer.Top': '0', 'vs:Layer.Bottom': '0', Width: num(w) });
    // Edges sit on the border itself, outside the padding box the layer counts from.
    a[`vs:Layer.${side[0].toUpperCase() + side.slice(1)}`] = '0';
    node.edge = side;
    out.push(node);
  }
  return out;
}

// ---------- writing the brushes ----------

const pt = (p, fw) => (fw === 'avalonia' ? `${num(p[0] * 100)}%,${num(p[1] * 100)}%` : `${num(p[0])},${num(p[1])}`);
const gradientStops = (s, ind) => s.map((x) => `${ind}  <GradientStop Color="${x.argb}" Offset="${num(x.at)}"/>`).join('\n');

/** XAML for one brush resource in one framework, or null where it has none (WinUI). */
export function brushXaml(key, spec, fw, ind = '') {
  if (typeof spec === 'string') return `${ind}<SolidColorBrush x:Key="${key}" Color="${spec}"/>`;
  if (spec.kind === 'solid') return `${ind}<SolidColorBrush x:Key="${key}" Color="${spec.argb}"/>`;
  if (fw !== 'wpf' && fw !== 'avalonia') return null;
  if (spec.kind === 'linear')
    return `${ind}<LinearGradientBrush x:Key="${key}" StartPoint="${pt(spec.start, fw)}" EndPoint="${pt(spec.end, fw)}">\n${gradientStops(spec.stops, ind)}\n${ind}</LinearGradientBrush>`;
  if (spec.kind === 'radial') {
    const geo = fw === 'avalonia'
      ? `Center="${pt(spec.center, fw)}" GradientOrigin="${pt(spec.center, fw)}" RadiusX="${num(spec.radius[0] * 100)}%" RadiusY="${num(spec.radius[1] * 100)}%"`
      : `Center="${pt(spec.center, fw)}" GradientOrigin="${pt(spec.center, fw)}" RadiusX="${num(spec.radius[0])}" RadiusY="${num(spec.radius[1])}"`;
    return `${ind}<RadialGradientBrush x:Key="${key}" ${geo}>\n${gradientStops(spec.stops, ind)}\n${ind}</RadialGradientBrush>`;
  }
  if (spec.kind === 'tile') {
    const { w, h } = spec;
    // The tile starts at the background position, as CSS repeats from there.
    const x = ((spec.x % w) + w) % w - w, y = ((spec.y % h) + h) % h - h;
    const rect = `${num(x)},${num(y)},${num(w)},${num(h)}`;
    const head = fw === 'avalonia'
      ? `<DrawingBrush x:Key="${key}" TileMode="Tile" Stretch="None" SourceRect="0,0,${num(w)},${num(h)}" DestinationRect="${rect}" AlignmentX="Left" AlignmentY="Top">`
      : `<DrawingBrush x:Key="${key}" TileMode="Tile" Stretch="None" Viewbox="0,0,${num(w)},${num(h)}" ViewboxUnits="Absolute" Viewport="${rect}" ViewportUnits="Absolute" AlignmentX="Left" AlignmentY="Top">`;
    // A transparent rectangle the size of the tile keeps the tile's bounds
    // when the shapes don't reach its edges.
    const shapes = [`<GeometryDrawing Brush="#00000000" Geometry="M0,0H${num(w)}V${num(h)}H0Z"/>`, ...spec.shapes.map((s) => {
      const geo = s.rect
        ? `M${num(s.rect[0])},${num(s.rect[1])}h${num(s.rect[2])}v${num(s.rect[3])}h${num(-s.rect[2])}Z`
        : `M${num(s.ellipse[0] - s.ellipse[2])},${num(s.ellipse[1])}a${num(s.ellipse[2])},${num(s.ellipse[3])} 0 1 0 ${num(2 * s.ellipse[2])},0a${num(s.ellipse[2])},${num(s.ellipse[3])} 0 1 0 ${num(-2 * s.ellipse[2])},0Z`;
      return `<GeometryDrawing Brush="${s.argb}" Geometry="${geo}"/>`;
    })];
    const group = fw === 'avalonia'
      ? `${ind}  <DrawingBrush.Drawing>\n${ind}    <DrawingGroup>\n${shapes.map((s) => `${ind}      ${s}`).join('\n')}\n${ind}    </DrawingGroup>\n${ind}  </DrawingBrush.Drawing>`
      : `${ind}  <DrawingBrush.Drawing>\n${ind}    <DrawingGroup>\n${shapes.map((s) => `${ind}      ${s}`).join('\n')}\n${ind}    </DrawingGroup>\n${ind}  </DrawingBrush.Drawing>`;
    return `${ind}${head}\n${group}\n${ind}</DrawingBrush>`;
  }
  throw new Error(`unknown brush ${spec.kind}`);
}
