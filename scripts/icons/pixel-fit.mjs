// Fits a glyph to the pixels of its 16 px master.
//
// At 16 px one pixel is 1.5 units of the 24 grid, and the 2 unit stroke is
// 1.33 px wide. A line whose centre lies on a pixel edge (3, 4.5, 6, 12 ...)
// smears over two pixels at two thirds strength; half a unit further it fills
// one pixel. So, as font hinting does, every straight line, the ends of large
// arcs and every dot moves to the nearest place where it is sharp, and the
// rest of the drawing follows in proportion. No line moves more than half a
// pixel. Even spacing stays even, and symmetric frames stay centred.
//
// A glyph can opt out by giving its own 16 px drawing in icons/src/glyphs.

import { absolutize, fmt } from '../xaml/svg.mjs';

const PX = 1.5; // units of the 24 grid in one pixel at 16 px
const SHIFTS = [0, -0.25, 0.25, -0.5, 0.5, -0.75, 0.75];
const mod = (v) => ((v % PX) + PX) % PX;
// Units between a line's centre and the nearest place where it is sharp.
const blur = (v) => Math.max(0, 0.5 - mod(v), mod(v) - 1);
/** Whether a straight line at this coordinate fills a pixel at 16 px. */
export const isSharp = (v) => blur(v) < 0.01;

const parse = (markup) => [...markup.matchAll(/<path d="([^"]*)"([^>]*?)\/>/g)].map(([, d, rest]) => ({ segs: absolutize(d), rest, filled: /fill="(?!none)/.test(rest) }));

// The coordinates that must be sharp, per axis: straight lines of 2.5 units
// and more, the ends of arcs of radius 5 and more, and the centres of dots.
export function lines(paths) {
  const at = [new Set(), new Set()];
  for (const { segs, filled } of paths) {
    if (filled) {
      const b = box(segs);
      if (b && b[2] - b[0] <= 3 && b[3] - b[1] <= 3) { at[0].add((b[0] + b[2]) / 2); at[1].add((b[1] + b[3]) / 2); }
      continue;
    }
    let x = 0, y = 0, sx = 0, sy = 0;
    const line = (nx, ny) => {
      if (Math.abs(nx - x) < 0.01 && Math.abs(ny - y) >= 2.5) at[0].add(x);
      if (Math.abs(ny - y) < 0.01 && Math.abs(nx - x) >= 2.5) at[1].add(y);
    };
    for (const s of segs) {
      if (s.c === 'Z') { line(sx, sy); [x, y] = [sx, sy]; continue; }
      const [nx, ny] = s.p.slice(-2);
      if (s.c === 'L') line(nx, ny);
      if (s.c === 'A' && s.p[0] >= 5 && s.p[1] >= 5) for (const [axis, v] of arcEnds(x, y, s.p)) at[axis].add(v);
      if (s.c === 'M') [sx, sy] = [nx, ny];
      [x, y] = [nx, ny];
    }
  }
  return at.map((set) => [...set].map((v) => Math.round(v * 1000) / 1000).sort((a, b) => a - b).filter((v, i, all) => !i || v - all[i - 1] > 0.01));
}

const box = (segs) => {
  const pts = segs.filter((s) => s.p.length).map((s) => s.p.slice(-2));
  if (segs.some((s) => 'CQA'.includes(s.c))) return null;
  const xs = pts.map((p) => p[0]), ys = pts.map((p) => p[1]);
  return [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
};

// Centre form of an arc (SVG 1.1 F.6.5): centre, radii, start angle, sweep.
function centre(x1, y1, [rx, ry, , large, sweep, x2, y2]) {
  const dx = (x1 - x2) / 2, dy = (y1 - y2) / 2;
  const l = (dx * dx) / (rx * rx) + (dy * dy) / (ry * ry);
  if (l > 1) { rx *= Math.sqrt(l); ry *= Math.sqrt(l); }
  const q = rx * rx * dy * dy + ry * ry * dx * dx;
  const co = (large === sweep ? -1 : 1) * Math.sqrt(Math.max(0, (rx * rx * ry * ry - q) / q));
  const cx = (co * rx * dy) / ry + (x1 + x2) / 2, cy = (-co * ry * dx) / rx + (y1 + y2) / 2;
  const a = Math.atan2((y1 - cy) / ry, (x1 - cx) / rx);
  let da = Math.atan2((y2 - cy) / ry, (x2 - cx) / rx) - a;
  if (sweep && da < 0) da += 2 * Math.PI;
  if (!sweep && da > 0) da -= 2 * Math.PI;
  return { cx, cy, rx, ry, a, da };
}
// The left, right, top and bottom points an arc passes through.
function arcEnds(x, y, p) {
  const { cx, cy, rx, ry, a, da } = centre(x, y, p);
  const hit = (angle) => { const t = ((((angle - a) * Math.sign(da)) % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI); return t <= Math.abs(da) + 1e-6; };
  return [[0, cx + rx, 0], [0, cx - rx, Math.PI], [1, cy + ry, Math.PI / 2], [1, cy - ry, -Math.PI / 2]].filter(([, , angle]) => hit(angle)).map(([axis, v]) => [axis, v]);
}

// Chooses a shift per line: sharp first, then even spacing, then a centred
// frame, then the smallest move.
function fitAxis(at) {
  if (!at.length || at.every(isSharp)) return at.map(() => 0);
  const own = (v, s) => blur(v + s) * 40 + Math.abs(s) * 0.6;
  const pair = (i, a, b) => { const gap = at[i + 1] - at[i], now = gap + b - a; return (Math.abs(b - a) / gap) * 6 + Math.max(0, Math.min(3, gap) - now) * 8; };
  let best = { cost: Infinity };
  for (const first of SHIFTS) {
    let states = new Map([[first, { cost: own(at[0], first), path: [first] }]]);
    for (let i = 1; i < at.length; i++) {
      const next = new Map();
      for (const s of SHIFTS) for (const [prev, st] of states) {
        const cost = st.cost + own(at[i], s) + pair(i - 1, prev, s);
        if (cost < (next.get(s)?.cost ?? Infinity)) next.set(s, { cost, path: [...st.path, s] });
      }
      states = next;
    }
    for (const [last, st] of states) {
      const out = Math.max(0, 1.75 - (at[0] + first), at.at(-1) + last - 22.25);
      const cost = st.cost + Math.abs(first + last) / 2 + out * 40;
      if (cost < best.cost - 1e-9) best = { cost, path: st.path };
    }
  }
  return best.path;
}

/** The markup of a glyph's 16 px master, made from its 24 px drawing. */
export function pixelFit(markup) {
  const paths = parse(markup);
  const at = lines(paths);
  const shift = at.map(fitAxis);
  if (shift.flat().every((s) => s === 0)) return markup;
  const warp = [0, 1].map((k) => (v) => {
    const [a, s] = [at[k], shift[k]];
    if (!a.length) return v;
    if (v <= a[0]) return v + s[0];
    if (v >= a.at(-1)) return v + s.at(-1);
    const i = a.findIndex((n) => n >= v) - 1;
    const t = (v - a[i]) / (a[i + 1] - a[i]);
    return v + s[i] + (s[i + 1] - s[i]) * t;
  });
  const bend = (k, lo, hi) => at[k].some((v) => v > lo + 0.01 && v < hi - 0.01);
  return paths.map(({ segs, rest, filled }) => {
    const b = filled && box(segs);
    if (b) {
      // A dot keeps its size and moves as a whole.
      const move = [0, 1].map((k) => warp[k]((b[k] + b[k + 2]) / 2) - (b[k] + b[k + 2]) / 2);
      return `<path d="${data(segs.map((s) => ({ c: s.c, p: s.p.map((v, i) => v + move[i % 2]) })))}"${rest}/>`;
    }
    const out = [];
    let x = 0, y = 0, sx = 0, sy = 0;
    for (const s of segs) {
      const pts = (p) => p.map((v, i) => warp[i % 2](v));
      if (s.c === 'A') {
        const { cx, cy, rx, ry, a, da } = centre(x, y, s.p);
        const straight = !bend(0, cx - rx, cx + rx) && !bend(1, cy - ry, cy + ry);
        const even = Math.abs(rx - ry) < 0.01;
        if (straight) {
          const size = (k, c, r) => (warp[k](c + r) - warp[k](c - r)) / 2;
          let nx = size(0, cx, rx), ny = size(1, cy, ry);
          // A part of a circle stays one: only whole ends are pinned to pixels.
          if (even && Math.abs(nx - ny) < 0.3) nx = ny = (nx + ny) / 2;
          out.push({ c: 'A', p: [nx, ny, s.p[2], s.p[3], s.p[4], ...pts(s.p.slice(5))] });
        } else {
          const n = Math.ceil(Math.abs(da) / (Math.PI / 2) - 1e-6), d = da / n, k = (4 / 3) * Math.tan(d / 4);
          for (let i = 0; i < n; i++) {
            const [t, u] = [a + d * i, a + d * (i + 1)];
            out.push({ c: 'C', p: pts([cx + rx * (Math.cos(t) - k * Math.sin(t)), cy + ry * (Math.sin(t) + k * Math.cos(t)), cx + rx * (Math.cos(u) + k * Math.sin(u)), cy + ry * (Math.sin(u) - k * Math.cos(u)), cx + rx * Math.cos(u), cy + ry * Math.sin(u)]) });
          }
        }
      } else out.push({ c: s.c, p: pts(s.p) });
      if (s.c === 'Z') [x, y] = [sx, sy];
      else { [x, y] = s.p.slice(-2); if (s.c === 'M') [sx, sy] = [x, y]; }
    }
    return `<path d="${data(out)}"${rest}/>`;
  }).join('');
}

const round = (v) => fmt(Math.round(v * 100) / 100);
function data(segs) {
  let x = 0, y = 0;
  return segs.map((s) => {
    const p = s.p.map(round);
    const [nx, ny] = p.slice(-2);
    let out = s.c === 'Z' ? 'Z' : `${s.c}${p.join(' ')}`;
    if (s.c === 'L' && ny === y) out = `H${nx}`;
    else if (s.c === 'L' && nx === x) out = `V${ny}`;
    if (s.c !== 'Z') [x, y] = [nx, ny];
    return out;
  }).join('');
}
