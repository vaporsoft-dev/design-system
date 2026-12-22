// How far an SVG's drawing reaches, stroke, caps and mitred joins included,
// measured against the viewBox of the <svg> that holds it. An <svg> clips what
// it draws to its viewBox, so anything past it is cut off on screen.
// Used by scripts/check.mjs for every file in icons/, and by
// scripts/clip-detect.js in the browser for inline SVG. Plain string parsing,
// no dependencies; covers path, rect, circle, ellipse, line, polyline,
// polygon and nested svg. Text is not measured here.

const num = /-?(?:\d+\.?\d*|\.\d+)(?:e[-+]?\d+)?/gi;
const attr = (tag, name) => {
  const m = tag.match(new RegExp(`\\s${name}\\s*=\\s*("([^"]*)"|'([^']*)')`));
  return m ? (m[2] ?? m[3]) : null;
};
// Presentation attributes may also sit in style="...".
const prop = (tag, name) => {
  const style = attr(tag, 'style');
  const m = style && style.match(new RegExp(`(?:^|;)\\s*${name}\\s*:\\s*([^;]+)`));
  return m ? m[1].trim() : attr(tag, name);
};

// Path data to subpaths of points. Points inside a curve are marked smooth so
// only real corners get a mitre.
function flatten(d) {
  const tokens = d.match(/[a-z]|-?(?:\d+\.?\d*|\.\d+)(?:e[-+]?\d+)?/gi) || [];
  const subs = [];
  let i = 0, cmd = '', x = 0, y = 0, sx = 0, sy = 0, cur = null, lastCtl = null;
  const n = () => Number(tokens[i++]);
  const start = (px, py) => { cur = { pts: [{ x: px, y: py }], closed: false }; subs.push(cur); sx = px; sy = py; };
  const line = (px, py) => { if (!cur) start(x, y); cur.pts.push({ x: px, y: py }); };
  const curve = (f) => { if (!cur) start(x, y); const S = 24; for (let k = 1; k <= S; k++) { const p = f(k / S); cur.pts.push({ x: p.x, y: p.y, smooth: k < S }); } };
  while (i < tokens.length) {
    if (/[a-z]/i.test(tokens[i])) cmd = tokens[i++];
    const rel = cmd === cmd.toLowerCase(), C = cmd.toUpperCase();
    const ox = rel ? x : 0, oy = rel ? y : 0;
    if (C === 'M') { x = ox + n(); y = oy + n(); start(x, y); cmd = rel ? 'l' : 'L'; lastCtl = null; }
    else if (C === 'L') { x = ox + n(); y = oy + n(); line(x, y); lastCtl = null; }
    else if (C === 'H') { x = ox + n(); line(x, y); lastCtl = null; }
    else if (C === 'V') { y = oy + n(); line(x, y); lastCtl = null; }
    else if (C === 'Z') { if (cur) { cur.closed = true; x = sx; y = sy; cur = null; } lastCtl = null; }
    else if (C === 'C' || C === 'S') {
      let x1, y1;
      if (C === 'C') { x1 = ox + n(); y1 = oy + n(); } else { x1 = lastCtl ? 2 * x - lastCtl.x : x; y1 = lastCtl ? 2 * y - lastCtl.y : y; }
      const x2 = ox + n(), y2 = oy + n(), ex = ox + n(), ey = oy + n(), x0 = x, y0 = y;
      curve((t) => { const u = 1 - t; return { x: u * u * u * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * ex, y: u * u * u * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * ey }; });
      lastCtl = { x: x2, y: y2 }; x = ex; y = ey;
    } else if (C === 'Q' || C === 'T') {
      let x1, y1;
      if (C === 'Q') { x1 = ox + n(); y1 = oy + n(); } else { x1 = lastCtl ? 2 * x - lastCtl.x : x; y1 = lastCtl ? 2 * y - lastCtl.y : y; }
      const ex = ox + n(), ey = oy + n(), x0 = x, y0 = y;
      curve((t) => { const u = 1 - t; return { x: u * u * x0 + 2 * u * t * x1 + t * t * ex, y: u * u * y0 + 2 * u * t * y1 + t * t * ey }; });
      lastCtl = { x: x1, y: y1 }; x = ex; y = ey;
    } else if (C === 'A') {
      let rx = Math.abs(n()), ry = Math.abs(n());
      const rot = (n() * Math.PI) / 180, large = n(), sweep = n(), ex = ox + n(), ey = oy + n();
      const x0 = x, y0 = y;
      if (!rx || !ry) line(ex, ey);
      else {
        // Endpoint to centre parameterisation (SVG implementation notes, F.6.5).
        const cos = Math.cos(rot), sin = Math.sin(rot);
        const dx = (x0 - ex) / 2, dy = (y0 - ey) / 2;
        const x1p = cos * dx + sin * dy, y1p = -sin * dx + cos * dy;
        const lam = (x1p * x1p) / (rx * rx) + (y1p * y1p) / (ry * ry);
        if (lam > 1) { rx *= Math.sqrt(lam); ry *= Math.sqrt(lam); }
        const num2 = rx * rx * ry * ry - rx * rx * y1p * y1p - ry * ry * x1p * x1p;
        const co = (large === sweep ? -1 : 1) * Math.sqrt(Math.max(0, num2 / (rx * rx * y1p * y1p + ry * ry * x1p * x1p)));
        const cxp = (co * rx * y1p) / ry, cyp = (-co * ry * x1p) / rx;
        const cx = cos * cxp - sin * cyp + (x0 + ex) / 2, cy = sin * cxp + cos * cyp + (y0 + ey) / 2;
        const ang = (ux, uy, vx, vy) => Math.atan2(ux * vy - uy * vx, ux * vx + uy * vy);
        const t1 = ang(1, 0, (x1p - cxp) / rx, (y1p - cyp) / ry);
        let dt = ang((x1p - cxp) / rx, (y1p - cyp) / ry, (-x1p - cxp) / rx, (-y1p - cyp) / ry);
        if (!sweep && dt > 0) dt -= 2 * Math.PI; else if (sweep && dt < 0) dt += 2 * Math.PI;
        curve((t) => { const a = t1 + dt * t; return { x: cx + rx * Math.cos(a) * cos - ry * Math.sin(a) * sin, y: cy + rx * Math.cos(a) * sin + ry * Math.sin(a) * cos }; });
      }
      x = ex; y = ey; lastCtl = null;
    } else i++; // unknown token: skip it
  }
  return subs;
}

// Every point the stroke can paint: the line's two edges, square or round caps
// at open ends, and the tip of each mitre that stays under the mitre limit.
export function strokeReach(subs, hw, cap, join, limit, add) {
  for (const { pts, closed } of subs) {
    for (const p of pts) add(p.x, p.y);
    if (!hw) continue;
    const m = pts.length;
    const dir = (a, b) => { const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1; return { x: dx / l, y: dy / l }; };
    for (let k = 0; k < m; k++) {
      const p = pts[k];
      const prev = k > 0 ? pts[k - 1] : closed ? pts[m - 1] : null;
      const next = k < m - 1 ? pts[k + 1] : closed ? pts[0] : null;
      for (const q of [prev, next]) {
        if (!q || (q.x === p.x && q.y === p.y)) continue;
        const d = dir(p, q);
        add(p.x - d.y * hw, p.y + d.x * hw); add(p.x + d.y * hw, p.y - d.x * hw);
      }
      if (!prev || !next) {
        // Open end: the cap.
        const q = prev || next;
        if (!q) { if (cap !== 'butt') { add(p.x - hw, p.y - hw); add(p.x + hw, p.y + hw); } continue; }
        const d = dir(q, p);
        if (cap === 'square') { add(p.x + (d.x - d.y) * hw, p.y + (d.y + d.x) * hw); add(p.x + (d.x + d.y) * hw, p.y + (d.y - d.x) * hw); }
        else if (cap === 'round') { add(p.x - hw, p.y - hw); add(p.x + hw, p.y + hw); }
      } else if (!p.smooth && join === 'miter') {
        const a = dir(prev, p), b = dir(p, next);
        const cosT = -(a.x * b.x + a.y * b.y); // cosine of the angle between the two segments
        const half = Math.sqrt(Math.max(0, (1 - cosT) / 2)); // sin of half that angle
        if (half > 1e-6 && 1 / half <= limit) {
          let bx = a.x - b.x, by = a.y - b.y; const l = Math.hypot(bx, by);
          if (l > 1e-9) { bx /= l; by /= l; add(p.x + (bx * hw) / half, p.y + (by * hw) / half); }
        }
      } else if (join === 'round') { add(p.x - hw, p.y - hw); add(p.x + hw, p.y + hw); }
    }
  }
}

// Each shape as subpaths of points; a(name) reads one of its attributes.
export const shapes = {
  path: (a) => flatten(a('d') || ''),
  rect: (a) => { const x = +(a('x') || 0), y = +(a('y') || 0), w = +(a('width') || 0), h = +(a('height') || 0); return [{ pts: [{ x, y }, { x: x + w, y }, { x: x + w, y: y + h }, { x, y: y + h }], closed: true }]; },
  line: (a) => [{ pts: [{ x: +(a('x1') || 0), y: +(a('y1') || 0) }, { x: +(a('x2') || 0), y: +(a('y2') || 0) }], closed: false }],
  polyline: (a) => { const v = ((a('points') || '').match(num) || []).map(Number); const pts = []; for (let k = 0; k + 1 < v.length; k += 2) pts.push({ x: v[k], y: v[k + 1] }); return [{ pts, closed: false }]; },
  polygon: (a) => { const s = shapes.polyline(a); s[0].closed = true; return s; },
  circle: (a) => ellipse(+(a('cx') || 0), +(a('cy') || 0), +(a('r') || 0), +(a('r') || 0)),
  ellipse: (a) => ellipse(+(a('cx') || 0), +(a('cy') || 0), +(a('rx') || 0), +(a('ry') || 0)),
};
function ellipse(cx, cy, rx, ry) {
  const pts = []; for (let k = 0; k < 64; k++) { const a = (k / 64) * 2 * Math.PI; pts.push({ x: cx + rx * Math.cos(a), y: cy + ry * Math.sin(a), smooth: true }); }
  return [{ pts, closed: true }];
}

// Returns, for every <svg> viewport in the text, how far the drawing reaches
// past its viewBox on each side, in viewBox units (0 when it stays inside),
// and the drawing's extent (for padding rules).
export function svgBounds(text) {
  const out = [];
  const stack = [];
  const inherit = (t, parent) => ({
    stroke: prop(t, 'stroke') ?? parent.stroke,
    width: prop(t, 'stroke-width') != null ? parseFloat(prop(t, 'stroke-width')) : parent.width,
    cap: prop(t, 'stroke-linecap') ?? parent.cap,
    join: prop(t, 'stroke-linejoin') ?? parent.join,
    limit: prop(t, 'stroke-miterlimit') != null ? +prop(t, 'stroke-miterlimit') : parent.limit,
  });
  const base = { stroke: 'none', width: 1, cap: 'butt', join: 'miter', limit: 4 };
  let skip = 0; // inside <defs>, <clipPath>, <mask>, <symbol>, <marker> or <pattern>
  const groups = [];
  for (const m of text.matchAll(/<(\/?)([a-zA-Z][\w:-]*)([^>]*?)(\/?)>/g)) {
    const [tag, close, name, , self] = m;
    const lname = name.toLowerCase();
    if (/^(defs|clippath|mask|symbol|marker|pattern)$/.test(lname)) { if (close) skip--; else if (!self) skip++; continue; }
    if (skip) continue;
    if (lname === 'svg') {
      if (close) { const vp = stack.pop(); out.push(vp); groups.pop(); continue; }
      const vb = (attr(tag, 'viewBox') || '').match(num)?.map(Number) || [0, 0, +(attr(tag, 'width') || 0), +(attr(tag, 'height') || 0)];
      const st = inherit(tag, groups.at(-1) || base);
      stack.push({ viewBox: vb, minX: Infinity, minY: Infinity, maxX: -Infinity, maxY: -Infinity, depth: stack.length });
      groups.push(st);
      continue;
    }
    if (lname === 'g') { if (close) groups.pop(); else if (!self) groups.push(inherit(tag, groups.at(-1) || base)); continue; }
    if (close || !shapes[lname] || !stack.length) continue;
    const st = inherit(tag, groups.at(-1) || base);
    const vp = stack.at(-1);
    const hw = st.stroke && st.stroke !== 'none' ? st.width / 2 : 0;
    strokeReach(shapes[lname]((n) => attr(tag, n)), hw, st.cap, st.join, st.limit, (x, y) => {
      vp.minX = Math.min(vp.minX, x); vp.minY = Math.min(vp.minY, y); vp.maxX = Math.max(vp.maxX, x); vp.maxY = Math.max(vp.maxY, y);
    });
  }
  return out.filter((v) => v.minX !== Infinity).map((v) => {
    const [x, y, w, h] = v.viewBox;
    const r = (n) => Math.max(0, Math.round(n * 100) / 100);
    return {
      depth: v.depth, viewBox: v.viewBox,
      extent: [v.minX, v.minY, v.maxX, v.maxY].map((n) => Math.round(n * 100) / 100),
      past: { left: r(x - v.minX), top: r(y - v.minY), right: r(v.maxX - (x + w)), bottom: r(v.maxY - (y + h)) },
    };
  });
}
