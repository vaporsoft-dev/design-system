// Turns simple filled shapes into PNG and ICO files without a browser, so a
// build gives the same pixels on every computer.
import { deflateSync, inflateSync } from 'node:zlib';
import { absolutize } from '../xaml/svg.mjs';

const SAMPLES = 8; // per pixel and direction

// Flattens path segments into closed polygons.
function polygons(segs) {
  const out = [];
  let poly = [], x = 0, y = 0;
  const curve = (n, at) => { for (let i = 1; i <= n; i++) poly.push(at(i / n)); };
  for (const { c, p } of segs) {
    if (c === 'M') { if (poly.length) out.push(poly); poly = [[p[0], p[1]]]; }
    else if (c === 'L') poly.push([p[0], p[1]]);
    else if (c === 'Q') { const [x0, y0] = [x, y]; curve(8, (t) => { const u = 1 - t; return [u * u * x0 + 2 * u * t * p[0] + t * t * p[2], u * u * y0 + 2 * u * t * p[1] + t * t * p[3]]; }); }
    else if (c === 'C') { const [x0, y0] = [x, y]; curve(12, (t) => { const u = 1 - t; return [u ** 3 * x0 + 3 * u * u * t * p[0] + 3 * u * t * t * p[2] + t ** 3 * p[4], u ** 3 * y0 + 3 * u * u * t * p[1] + 3 * u * t * t * p[3] + t ** 3 * p[5]]; }); }
    else if (c === 'A') throw new Error('raster: arcs are not supported, use curves');
    if (c !== 'Z') [x, y] = p.slice(-2);
  }
  if (poly.length) out.push(poly);
  return out;
}

/** Path segments of a rectangle with rounded corners. */
export function rect(x, y, w, h, r = 0) {
  if (!r) return absolutize(`M${x} ${y}h${w}v${h}h${-w}Z`);
  const k = r * 0.44772; // distance from the corner to the control point
  return absolutize(`M${x + r} ${y}H${x + w - r}C${x + w - k} ${y} ${x + w} ${y + k} ${x + w} ${y + r}V${y + h - r}C${x + w} ${y + h - k} ${x + w - k} ${y + h} ${x + w - r} ${y + h}H${x + r}C${x + k} ${y + h} ${x} ${y + h - k} ${x} ${y + h - r}V${y + r}C${x} ${y + k} ${x + k} ${y} ${x + r} ${y}Z`);
}

// How much of every pixel a shape covers, 0 to 1 (nonzero fill rule).
function coverage(segs, size, scale) {
  const n = size * SAMPLES, k = scale * SAMPLES;
  const edges = polygons(segs).flatMap((poly) => poly.map((a, i) => [a, poly[(i + 1) % poly.length]])).filter(([a, b]) => a[1] !== b[1])
    .map(([a, b]) => (a[1] < b[1] ? { x: a[0] * k, y: a[1] * k, X: b[0] * k, Y: b[1] * k, w: 1 } : { x: b[0] * k, y: b[1] * k, X: a[0] * k, Y: a[1] * k, w: -1 }));
  const cover = new Float64Array(size * size);
  for (let row = 0; row < n; row++) {
    const at = row + 0.5;
    const hits = edges.filter((e) => e.y <= at && e.Y > at).map((e) => [e.x + ((at - e.y) / (e.Y - e.y)) * (e.X - e.x), e.w]).sort((a, b) => a[0] - b[0]);
    for (let i = 0, wind = 0; i < hits.length - 1; i++) {
      wind += hits[i][1];
      if (!wind) continue;
      const from = Math.max(0, hits[i][0]) / SAMPLES, to = Math.min(n, hits[i + 1][0]) / SAMPLES;
      for (let px = Math.floor(from); px < to; px++) cover[Math.floor(row / SAMPLES) * size + px] += Math.max(0, Math.min(to, px + 1) - Math.max(from, px)) / SAMPLES;
    }
  }
  return cover;
}

/** RGBA pixels of [{ segs, fill: '#rrggbb' }] drawn on a grid of `grid` units. */
export function draw(shapes, size, grid) {
  const px = new Float64Array(size * size * 4);
  for (const { segs, fill } of shapes) {
    const rgb = [1, 3, 5].map((i) => parseInt(fill.slice(i, i + 2), 16));
    coverage(segs, size, size / grid).forEach((a, i) => {
      if (!a) return;
      a = Math.min(1, a);
      const under = px[i * 4 + 3], alpha = a + under * (1 - a);
      for (let c = 0; c < 3; c++) px[i * 4 + c] = (rgb[c] * a + px[i * 4 + c] * under * (1 - a)) / alpha;
      px[i * 4 + 3] = alpha;
    });
  }
  return Buffer.from(px.map((v, i) => Math.round(i % 4 === 3 ? v * 255 : v)));
}

const CRC = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; });
const crc = (buf) => (buf.reduce((c, b) => CRC[(c ^ b) & 255] ^ (c >>> 8), 0xffffffff) ^ 0xffffffff) >>> 0;
const chunk = (type, data) => {
  const body = Buffer.concat([Buffer.from(type, 'latin1'), data]);
  const out = Buffer.alloc(body.length + 8);
  out.writeUInt32BE(data.length, 0);
  body.copy(out, 4);
  out.writeUInt32BE(crc(body), body.length + 4);
  return out;
};
const HEAD = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);

/** A PNG file from RGBA pixels. */
export function png(pixels, size) {
  const head = Buffer.alloc(13);
  head.writeUInt32BE(size, 0);
  head.writeUInt32BE(size, 4);
  head.set([8, 6, 0, 0, 0], 8);
  const rows = Buffer.alloc(size * (size * 4 + 1));
  for (let y = 0; y < size; y++) pixels.copy(rows, y * (size * 4 + 1) + 1, y * size * 4, (y + 1) * size * 4);
  return Buffer.concat([HEAD, chunk('IHDR', head), chunk('IDAT', deflateSync(rows, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

/** An ICO file that holds PNG images: [{ size, data }]. */
export function ico(images) {
  const head = Buffer.alloc(6 + images.length * 16);
  head.writeUInt16LE(1, 2);
  head.writeUInt16LE(images.length, 4);
  let at = head.length;
  images.forEach(({ size, data }, i) => {
    const e = 6 + i * 16;
    head.set([size % 256, size % 256, 0, 0, 1, 0, 32, 0], e);
    head.writeUInt32LE(data.length, e + 8);
    head.writeUInt32LE(at, e + 12);
    at += data.length;
  });
  return Buffer.concat([head, ...images.map((i) => i.data)]);
}

// The pixels in a PNG or ICO made here. Compressed bytes differ between zlib
// versions, so a check compares these instead.
function* pixelData(file) {
  for (let at = file.indexOf('IDAT', 0, 'latin1'); at > 0; at = file.indexOf('IDAT', at + 4, 'latin1')) yield inflateSync(file.subarray(at + 4, at + 4 + file.readUInt32BE(at - 4)));
}
/** Whether two PNG or ICO files hold the same pixels. */
export const samePixels = (a, b) => { const [x, y] = [[...pixelData(a)], [...pixelData(b)]]; return x.length === y.length && x.every((p, i) => p.equals(y[i])); };
