// Small, dependency-free SVG reader for the Vaporsoft icon set.
// It understands exactly what the icons use: nested <svg> with viewBox,
// <path>, <rect> (with rx/ry), <circle> and <text>, plus presentation
// attributes (fill, stroke, stroke-width, caps, joins, opacities, color).
// Every shape is flattened to absolute path data in the root viewBox, so
// the XAML side never needs transforms.

const num = (v, d = 0) => (v === undefined || v === '' ? d : parseFloat(v));

export function fmt(n) {
  const r = Math.round(n * 1000) / 1000;
  return (Object.is(r, -0) ? 0 : r).toString();
}

// ---------- XML ----------

export function parseSvg(src) {
  src = src
    .replace(/<\?xml[^>]*\?>/g, '')
    .replace(/<metadata>[\s\S]*?<\/metadata>/g, '')
    .replace(/<!--[\s\S]*?-->/g, '');
  const root = { tag: '#root', attrs: {}, children: [] };
  const stack = [root];
  const re = /<(\/?)([a-zA-Z][\w:.-]*)((?:\s+[\w:.-]+\s*=\s*"[^"]*")*)\s*(\/?)>|([^<]+)/g;
  let m;
  while ((m = re.exec(src))) {
    if (m[5] !== undefined) {
      const t = m[5];
      if (t.trim()) stack[stack.length - 1].children.push({ tag: '#text', text: t });
      continue;
    }
    const [, close, tag, rawAttrs, selfClose] = m;
    if (close) {
      if (stack.length > 1) stack.pop();
      continue;
    }
    const attrs = {};
    rawAttrs.replace(/([\w:.-]+)\s*=\s*"([^"]*)"/g, (_, k, v) => {
      attrs[k] = v;
    });
    if (attrs.style) {
      for (const part of attrs.style.split(';')) {
        const i = part.indexOf(':');
        if (i > 0) attrs[part.slice(0, i).trim()] ??= part.slice(i + 1).trim();
      }
    }
    const node = { tag, attrs, children: [] };
    stack[stack.length - 1].children.push(node);
    if (!selfClose) stack.push(node);
  }
  const svg = root.children.find((n) => n.tag === 'svg');
  if (!svg) throw new Error('no <svg> element');
  return svg;
}

const decode = (s) =>
  s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&#39;/g, "'").replace(/&amp;/g, '&');

// ---------- path data ----------

const ARGS = { M: 2, L: 2, H: 1, V: 1, C: 6, S: 4, Q: 4, T: 2, A: 7, Z: 0 };

function tokenize(d) {
  const out = [];
  const re = /([MmLlHhVvCcSsQqTtAaZz])|(-?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?)/g;
  let m;
  while ((m = re.exec(d))) out.push(m[1] ?? parseFloat(m[2]));
  return out;
}

// Arc flags may be written without separators ("a1 1 0 011 1"), so read
// arc arguments character by character.
const NUMBER = /^-?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?/;

function readArcFlags(d) {
  return d.replace(/([Aa])([^MmLlHhVvCcSsQqTtAaZz]*)/g, (_, cmd, body) => {
    const out = [];
    let s = body;
    // Arguments come in groups of 7: rx ry rotation large-arc sweep x y.
    for (let idx = 0; (s = s.replace(/^[\s,]+/, '')); idx++) {
      const isFlag = idx % 7 === 3 || idx % 7 === 4;
      const tok = isFlag ? s[0] : NUMBER.exec(s)?.[0];
      if (!tok) break;
      out.push(tok);
      s = s.slice(tok.length);
    }
    return cmd + out.join(' ');
  });
}

// Returns absolute segments: [{c:'M', p:[x,y]}, ...] with C/Q/A/L/Z only
// (H, V, S, T are expanded so any affine transform is safe).
export function absolutize(d) {
  const t = tokenize(readArcFlags(d));
  const segs = [];
  let i = 0;
  let cmd = null;
  let x = 0, y = 0, sx = 0, sy = 0;
  let lastC = null, lastQ = null; // reflected control points
  while (i < t.length) {
    if (typeof t[i] === 'string') cmd = t[i++];
    else if (!cmd) throw new Error('path data starts without a command');
    const up = cmd.toUpperCase();
    const rel = cmd !== up;
    if (up === 'Z') {
      segs.push({ c: 'Z', p: [] });
      x = sx; y = sy;
      lastC = lastQ = null;
      continue;
    }
    const n = ARGS[up];
    const a = t.slice(i, i + n);
    if (a.length < n || a.some((v) => typeof v !== 'number')) throw new Error(`bad args for ${cmd} in ${d}`);
    i += n;
    const ox = rel ? x : 0, oy = rel ? y : 0;
    switch (up) {
      case 'M':
        x = a[0] + ox; y = a[1] + oy; sx = x; sy = y;
        segs.push({ c: 'M', p: [x, y] });
        cmd = rel ? 'l' : 'L';
        lastC = lastQ = null;
        break;
      case 'L':
        x = a[0] + ox; y = a[1] + oy;
        segs.push({ c: 'L', p: [x, y] });
        lastC = lastQ = null;
        break;
      case 'H':
        x = a[0] + (rel ? x : 0);
        segs.push({ c: 'L', p: [x, y] });
        lastC = lastQ = null;
        break;
      case 'V':
        y = a[0] + (rel ? y : 0);
        segs.push({ c: 'L', p: [x, y] });
        lastC = lastQ = null;
        break;
      case 'C': {
        const p = [a[0] + ox, a[1] + oy, a[2] + ox, a[3] + oy, a[4] + ox, a[5] + oy];
        segs.push({ c: 'C', p });
        lastC = [p[2], p[3]]; lastQ = null;
        x = p[4]; y = p[5];
        break;
      }
      case 'S': {
        const c1 = lastC ? [2 * x - lastC[0], 2 * y - lastC[1]] : [x, y];
        const p = [c1[0], c1[1], a[0] + ox, a[1] + oy, a[2] + ox, a[3] + oy];
        segs.push({ c: 'C', p });
        lastC = [p[2], p[3]]; lastQ = null;
        x = p[4]; y = p[5];
        break;
      }
      case 'Q': {
        const p = [a[0] + ox, a[1] + oy, a[2] + ox, a[3] + oy];
        segs.push({ c: 'Q', p });
        lastQ = [p[0], p[1]]; lastC = null;
        x = p[2]; y = p[3];
        break;
      }
      case 'T': {
        const c1 = lastQ ? [2 * x - lastQ[0], 2 * y - lastQ[1]] : [x, y];
        const p = [c1[0], c1[1], a[0] + ox, a[1] + oy];
        segs.push({ c: 'Q', p });
        lastQ = c1; lastC = null;
        x = p[2]; y = p[3];
        break;
      }
      case 'A': {
        x = a[5] + ox; y = a[6] + oy;
        segs.push({ c: 'A', p: [Math.abs(a[0]), Math.abs(a[1]), a[2], a[3] ? 1 : 0, a[4] ? 1 : 0, x, y] });
        lastC = lastQ = null;
        break;
      }
    }
  }
  return segs;
}

// Affine transform without rotation or skew: x' = a*x + e, y' = d*y + f.
export function transformSegs(segs, { a = 1, d = 1, e = 0, f = 0 }) {
  const X = (v) => a * v + e;
  const Y = (v) => d * v + f;
  return segs.map((s) => {
    switch (s.c) {
      case 'M':
      case 'L':
        return { c: s.c, p: [X(s.p[0]), Y(s.p[1])] };
      case 'C':
        return { c: 'C', p: [X(s.p[0]), Y(s.p[1]), X(s.p[2]), Y(s.p[3]), X(s.p[4]), Y(s.p[5])] };
      case 'Q':
        return { c: 'Q', p: [X(s.p[0]), Y(s.p[1]), X(s.p[2]), Y(s.p[3])] };
      case 'A': {
        const flip = a * d < 0;
        return {
          c: 'A',
          p: [s.p[0] * Math.abs(a), s.p[1] * Math.abs(d), s.p[2], s.p[3], flip ? 1 - s.p[4] : s.p[4], X(s.p[5]), Y(s.p[6])],
        };
      }
      default:
        return s;
    }
  });
}

// XAML path markup (valid for WPF, WinUI 3 and Avalonia). F1 = nonzero,
// which is SVG's default fill rule; XAML's own default is even-odd.
export function toXamlPath(segs, fillRule = 'nonzero') {
  const parts = [fillRule === 'evenodd' ? 'F0' : 'F1'];
  for (const s of segs) {
    const p = s.p.map(fmt);
    switch (s.c) {
      case 'M':
      case 'L':
        parts.push(`${s.c}${p[0]},${p[1]}`);
        break;
      case 'C':
        parts.push(`C${p[0]},${p[1]} ${p[2]},${p[3]} ${p[4]},${p[5]}`);
        break;
      case 'Q':
        parts.push(`Q${p[0]},${p[1]} ${p[2]},${p[3]}`);
        break;
      case 'A':
        parts.push(`A${p[0]},${p[1]} ${p[2]} ${p[3]} ${p[4]} ${p[5]},${p[6]}`);
        break;
      case 'Z':
        parts.push('Z');
        break;
    }
  }
  return parts.join(' ');
}

// Points along an SVG arc (endpoint parameterisation, SVG 1.1 F.6.5).
function arcPoints(x1, y1, [rx, ry, , large, sweep, x2, y2], n = 24) {
  if (!rx || !ry) return [[x2, y2]];
  const dx = (x1 - x2) / 2, dy = (y1 - y2) / 2;
  const lambda = (dx * dx) / (rx * rx) + (dy * dy) / (ry * ry);
  if (lambda > 1) { rx *= Math.sqrt(lambda); ry *= Math.sqrt(lambda); }
  const sign = large === sweep ? -1 : 1;
  const num2 = rx * rx * ry * ry - rx * rx * dy * dy - ry * ry * dx * dx;
  const co = sign * Math.sqrt(Math.max(0, num2 / (rx * rx * dy * dy + ry * ry * dx * dx)));
  const cx = co * ((rx * dy) / ry) + (x1 + x2) / 2, cy = co * (-(ry * dx) / rx) + (y1 + y2) / 2;
  const a1 = Math.atan2((y1 - cy) / ry, (x1 - cx) / rx);
  let da = Math.atan2((y2 - cy) / ry, (x2 - cx) / rx) - a1;
  if (sweep && da < 0) da += 2 * Math.PI;
  if (!sweep && da > 0) da -= 2 * Math.PI;
  return Array.from({ length: n + 1 }, (_, i) => [cx + rx * Math.cos(a1 + (da * i) / n), cy + ry * Math.sin(a1 + (da * i) / n)]);
}

// Bounds of a path (Bezier control points included, so never too small),
// enough to tell whether a shape can reach outside its viewport.
export function bounds(segs, pad = 0) {
  let x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity;
  const add = (px, py) => {
    x0 = Math.min(x0, px); y0 = Math.min(y0, py);
    x1 = Math.max(x1, px); y1 = Math.max(y1, py);
  };
  let x = 0, y = 0;
  for (const s of segs) {
    if (s.c === 'A') for (const [px, py] of arcPoints(x, y, s.p)) add(px, py);
    else for (let i = 0; i < s.p.length; i += 2) add(s.p[i], s.p[i + 1]);
    if (s.p.length) [x, y] = s.p.slice(-2);
  }
  return { x0: x0 - pad, y0: y0 - pad, x1: x1 + pad, y1: y1 + pad };
}

function rectPath(x, y, w, h, rx, ry) {
  if (rx === undefined && ry === undefined) rx = ry = 0;
  else if (rx === undefined) rx = ry;
  else if (ry === undefined) ry = rx;
  rx = Math.min(rx, w / 2);
  ry = Math.min(ry, h / 2);
  if (!rx || !ry) return `M${x} ${y}H${x + w}V${y + h}H${x}Z`;
  return (
    `M${x + rx} ${y}H${x + w - rx}A${rx} ${ry} 0 0 1 ${x + w} ${y + ry}` +
    `V${y + h - ry}A${rx} ${ry} 0 0 1 ${x + w - rx} ${y + h}` +
    `H${x + rx}A${rx} ${ry} 0 0 1 ${x} ${y + h - ry}` +
    `V${y + ry}A${rx} ${ry} 0 0 1 ${x + rx} ${y}Z`
  );
}

function ellipsePath(cx, cy, rx, ry) {
  return `M${cx - rx} ${cy}A${rx} ${ry} 0 1 0 ${cx + rx} ${cy}A${rx} ${ry} 0 1 0 ${cx - rx} ${cy}Z`;
}

function circlePath(cx, cy, r) {
  return `M${cx - r} ${cy}A${r} ${r} 0 1 0 ${cx + r} ${cy}A${r} ${r} 0 1 0 ${cx - r} ${cy}Z`;
}

// ---------- flattening ----------

const INHERIT = [
  'fill', 'stroke', 'stroke-width', 'stroke-linecap', 'stroke-linejoin', 'stroke-miterlimit',
  'stroke-opacity', 'fill-opacity', 'fill-rule', 'color', 'font-family', 'font-size', 'font-weight',
  'letter-spacing', 'text-anchor',
];

const compose = (p, c) => ({ a: p.a * c.a, d: p.d * c.d, e: p.a * c.e + p.e, f: p.d * c.f + p.f });

// translate() and scale() only: the shapes stay axis-aligned, so they can
// be flattened without a matrix. Anything else is refused.
function parseTransform(v) {
  let t = { a: 1, d: 1, e: 0, f: 0 };
  const re = /(translate|scale)\(([^)]*)\)/g;
  if (v.replace(re, '').trim()) throw new Error(`transform "${v}" is not supported`);
  for (const [, fn, args] of v.matchAll(re)) {
    const [x, y] = args.trim().split(/[\s,]+/).map(Number);
    t = compose(t, fn === 'translate' ? { a: 1, d: 1, e: x, f: y ?? 0 } : { a: x, d: y ?? x, e: 0, f: 0 });
  }
  return t;
}

function viewBoxTransform(attrs) {
  const vb = (attrs.viewBox || '').trim().split(/[\s,]+/).map(Number);
  const x = num(attrs.x), y = num(attrs.y);
  if (vb.length !== 4) return { a: 1, d: 1, e: x, f: y };
  const [minX, minY, vbW, vbH] = vb;
  const w = num(attrs.width, vbW), h = num(attrs.height, vbH);
  const s = Math.min(w / vbW, h / vbH); // preserveAspectRatio="xMidYMid meet"
  const tx = x + (w - vbW * s) / 2 - minX * s;
  const ty = y + (h - vbH * s) / 2 - minY * s;
  return { a: s, d: s, e: tx, f: ty };
}

// Paint value -> { kind: 'none' | 'current' | 'color', color: '#rrggbb', opacity }
function paint(value, ctx, lenient, raw) {
  if (value === undefined || value === 'none' || value === 'transparent') return null;
  // raw: leave CSS colours (var(), rgb()) for the caller to resolve.
  if (raw) return value === 'currentColor' ? { kind: 'current' } : { kind: 'css', value: value.trim() };
  if (value === 'currentColor') {
    if (ctx.color && ctx.color !== 'currentColor') return { kind: 'color', color: lenient ? '#000000' : normHex(ctx.color) };
    return { kind: 'current' };
  }
  // Snippets may colour icons with CSS variables; matching ignores colour.
  if (lenient && !/^#|^[a-z]+$/i.test(value.trim())) return { kind: 'color', color: '#000000' };
  return { kind: 'color', color: normHex(value) };
}

function normHex(v) {
  v = v.trim().toLowerCase();
  if (/^#[0-9a-f]{3}$/.test(v)) return '#' + [...v.slice(1)].map((c) => c + c).join('');
  if (/^#[0-9a-f]{6}$/.test(v)) return v;
  const named = { white: '#ffffff', black: '#000000' };
  if (named[v]) return named[v];
  throw new Error(`unsupported colour ${v}`);
}

/**
 * Flatten an SVG document into drawables in root viewBox units.
 * opts.text(textNode, style, transform) -> segs | null lays out <text>;
 * opts.textItem keeps each <text> as an item of its own ({ text, fill }).
 * Returns { width, height, items: [{ segs, clip, fill, stroke, strokeWidth, cap, join, miter, opacity, fillRule }] }
 */
export function flatten(svg, opts = {}) {
  const vb = (svg.attrs.viewBox || `0 0 ${svg.attrs.width} ${svg.attrs.height}`).trim().split(/[\s,]+/).map(Number);
  const rootT = { a: 1, d: 1, e: -vb[0], f: -vb[1] };
  const items = [];
  const base = { fill: '#000000', 'stroke-width': '1', 'stroke-linecap': 'butt', 'stroke-linejoin': 'miter', 'stroke-miterlimit': '4' };

  // opts.css(node, ancestors) adds what a stylesheet sets on the node.
  const lineage = [];
  function styleOf(node, parent) {
    const s = { ...parent };
    for (const k of INHERIT) if (node.attrs[k] !== undefined) s[k] = node.attrs[k];
    if (opts.css) Object.assign(s, opts.css(node, lineage));
    return s;
  }

  function emit(segs, node, style, T, clip) {
    const scale = Math.sqrt(Math.abs(T.a * T.d));
    const op = num(node.attrs.opacity, 1);
    const fill = paint(style.fill, style, opts.lenient, opts.raw);
    const stroke = paint(style.stroke, style, opts.lenient, opts.raw);
    if (fill) fill.opacity = num(style['fill-opacity'], 1);
    if (stroke) stroke.opacity = num(style['stroke-opacity'], 1);
    if (!fill && !stroke) return;
    const flat = transformSegs(segs, T);
    const strokeWidth = num(style['stroke-width'], 1) * scale;
    // <svg> viewports clip their content, so keep the clip only where a
    // shape (with its stroke and miters) can reach past it.
    const b = bounds(flat, stroke ? (strokeWidth / 2) * Math.SQRT2 : 0);
    const needsClip = b.x0 < clip.x0 || b.y0 < clip.y0 || b.x1 > clip.x1 || b.y1 > clip.y1;
    items.push({
      segs: flat,
      clip: needsClip ? clip : null,
      fill,
      stroke,
      strokeWidth,
      cap: style['stroke-linecap'],
      join: style['stroke-linejoin'],
      miter: num(style['stroke-miterlimit'], 4),
      opacity: op,
      fillRule: style['fill-rule'] === 'evenodd' ? 'evenodd' : 'nonzero',
    });
  }

  function walk(node, style, T, clip, isRoot) {
    if (node.tag === 'svg') {
      const s = styleOf(node, style);
      let t = T, c = clip;
      if (!isRoot) {
        const A = node.attrs;
        const x = T.a * num(A.x) + T.e, y = T.d * num(A.y) + T.f;
        const w = T.a * num(A.width), h = T.d * num(A.height);
        c = { x0: Math.max(clip.x0, x), y0: Math.max(clip.y0, y), x1: Math.min(clip.x1, x + w), y1: Math.min(clip.y1, y + h) };
        t = compose(T, viewBoxTransform(A));
      }
      lineage.push(node);
      for (const child of node.children) walk(child, s, t, c, false);
      lineage.pop();
      return;
    }
    if (node.tag === 'g') {
      const s = styleOf(node, style);
      const t = node.attrs.transform ? compose(T, parseTransform(node.attrs.transform)) : T;
      lineage.push(node);
      for (const child of node.children) walk(child, s, t, clip, false);
      lineage.pop();
      return;
    }
    if (node.attrs.transform) T = compose(T, parseTransform(node.attrs.transform));
    const s = styleOf(node, style);
    const A = node.attrs;
    if (node.tag === 'path') emit(absolutize(A.d), node, s, T, clip);
    else if (node.tag === 'rect')
      emit(absolutize(rectPath(num(A.x), num(A.y), num(A.width), num(A.height), A.rx && num(A.rx), A.ry && num(A.ry))), node, s, T, clip);
    else if (node.tag === 'circle') emit(absolutize(circlePath(num(A.cx), num(A.cy), num(A.r))), node, s, T, clip);
    else if (node.tag === 'ellipse') emit(absolutize(ellipsePath(num(A.cx), num(A.cy), num(A.rx), num(A.ry))), node, s, T, clip);
    else if (node.tag === 'line') emit(absolutize(`M${num(A.x1)} ${num(A.y1)}L${num(A.x2)} ${num(A.y2)}`), node, { ...s, fill: 'none' }, T, clip);
    else if (node.tag === 'polyline' || node.tag === 'polygon') {
      const pts = (A.points || '').trim().split(/[\s,]+/).map(Number);
      let d = '';
      for (let i = 0; i + 1 < pts.length; i += 2) d += `${i ? 'L' : 'M'}${pts[i]} ${pts[i + 1]}`;
      emit(absolutize(d + (node.tag === 'polygon' ? 'Z' : '')), node, s, T, clip);
    }
    else if (node.tag === 'text' && opts.textItem) {
      // Kept as text (component drawings): its baseline point and style.
      const content = decode(node.children.filter((c) => c.tag === '#text').map((c) => c.text).join(''));
      const fill = paint(s.fill, s, opts.lenient, opts.raw);
      if (fill) fill.opacity = num(s['fill-opacity'], 1);
      items.push({ text: { content, x: T.a * num(A.x) + T.e, y: T.d * num(A.y) + T.f, scale: Math.abs(T.a), style: s }, fill, opacity: num(A.opacity, 1) });
    }
    else if (node.tag === 'text') {
      if (!opts.text) throw new Error('icon has <text> but no text layout was given');
      const content = decode(node.children.filter((c) => c.tag === '#text').map((c) => c.text).join(''));
      const segs = opts.text({ content, x: num(A.x), y: num(A.y), textLength: A.textLength && num(A.textLength), lengthAdjust: A.lengthAdjust }, s);
      // Text is filled, never stroked, in this icon set.
      emit(segs, node, { ...s, stroke: 'none' }, T, clip);
    } else if (['metadata', 'title', 'desc', 'defs', '#text'].includes(node.tag)) {
      /* ignore */
    } else throw new Error(`unsupported element <${node.tag}>`);
  }

  walk(svg, styleOf(svg, base), rootT, { x0: 0, y0: 0, x1: vb[2], y1: vb[3] }, true);
  return { width: vb[2], height: vb[3], items };
}
