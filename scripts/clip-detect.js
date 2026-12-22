// Finds anything a box cuts off: text, borders, outlines, focus rings,
// shadows and SVG drawing that run past the edge of an element that clips
// (overflow hidden or clip, or a scroll box that has nothing to scroll), or
// past the viewBox of their <svg>. Runs in the browser on a rendered
// document; no dependencies. Used by scripts/clipcheck.html, which
// `npm run check:clip` and the /clipcheck.html page run.
//
// What counts:
// - Text is measured by its ink: the glyphs' real outline from canvas text
//   metrics, so a font's tall line box or trailing letter spacing is not a
//   false alarm, while a cut-off last letter is.
// - Something fully outside the clipping box is hidden on purpose (a closed
//   panel, a slide not shown) and does not count; only a partial cut does.
// - Text in a box with text-overflow: ellipsis is truncated on purpose.
// - Screen-reader-only content (clip, clip-path or a 1 px box) is skipped.
// - A box may tuck 1 px under its clipping parent's edge (joined borders).

const SVG = 'http://www.w3.org/2000/svg';
const GEOMETRY = 'path,line,rect,circle,ellipse,polyline,polygon,use,image,text';
const HIDDEN_SVG = 'defs,clipPath,mask,symbol,marker,pattern';
const FOCUSABLE = 'a[href],button,input:not([type=hidden]),select,textarea,summary,[tabindex]:not([tabindex="-1"]),[contenteditable=""],[contenteditable=true]';

export async function findClipping(doc, opts = {}) {
  const tol = opts.tolerance ?? 0.5; // CSS px on screen
  const boxTol = opts.boxTolerance ?? 1;
  const win = doc.defaultView;
  await doc.fonts.ready;
  const style = (el) => win.getComputedStyle(el);
  const issues = [];
  const ctx = doc.createElement('canvas').getContext('2d');

  // Whether an element is skipped with everything inside it.
  const skipCache = new Map();
  function skipped(el) {
    if (!el || el === doc.body || el === doc.documentElement) return false;
    if (skipCache.has(el)) return skipCache.get(el);
    const s = style(el);
    let out = s.display === 'none' || s.visibility === 'hidden' || s.visibility === 'collapse' || s.opacity === '0'
      || (s.clip && s.clip !== 'auto') || (s.clipPath && s.clipPath !== 'none')
      || (s.position === 'absolute' && el.offsetWidth <= 1 && el.offsetHeight <= 1 && s.overflow !== 'visible')
      || el.closest('[data-clip-ok]') === el;
    if (!out) out = skipped(el.parentElement);
    skipCache.set(el, out);
    return out;
  }

  // The scale between an element's own CSS pixels and screen pixels (zoom, transforms).
  const scaleOf = (el, r) => (el.offsetWidth ? r.width / el.offsetWidth : el.offsetHeight ? r.height / el.offsetHeight : 1);

  // The box an element clips its content to, per axis, or null.
  const clipBoxCache = new Map();
  function clipBox(el) {
    if (clipBoxCache.has(el)) return clipBoxCache.get(el);
    let out = null;
    const s = style(el);
    const paint = /paint|strict|content/.test(s.contain);
    const ox = s.overflowX, oy = s.overflowY;
    if (paint || ox !== 'visible' || oy !== 'visible') {
      const r = el.getBoundingClientRect();
      const k = scaleOf(el, r);
      const box = {
        l: r.left + parseFloat(s.borderLeftWidth) * k, t: r.top + parseFloat(s.borderTopWidth) * k,
        r: r.right - parseFloat(s.borderRightWidth) * k, b: r.bottom - parseFloat(s.borderBottomWidth) * k,
      };
      // A scroll box clips only on an axis where it has nothing to scroll:
      // where it does scroll, the rest is one scroll away, not cut off.
      const scrolls = (o) => o === 'auto' || o === 'scroll';
      const overX = el.scrollWidth - el.clientWidth, overY = el.scrollHeight - el.clientHeight;
      const x = paint || ox === 'hidden' || ox === 'clip' || (scrolls(ox) && overX < 1);
      const y = paint || oy === 'hidden' || oy === 'clip' || (scrolls(oy) && overY < 1);
      // A scroll box that scrolls by a sliver is almost always a mistake.
      for (const [axis, o, over] of [['x', ox, overX], ['y', oy, overY]]) {
        if (scrolls(o) && over >= 1 && over <= 6 && el.clientWidth > 0 && el.clientHeight > 0) {
          issues.push({ kind: 'scroll', axis, px: over, el, clipper: el, note: `scrolls ${over}px ${axis === 'x' ? 'sideways' : 'up and down'}` });
        }
      }
      if (x || y) out = { el, box, x, y, ellipsis: s.textOverflow === 'ellipsis' };
    }
    clipBoxCache.set(el, out);
    return out;
  }

  // The ancestors that clip an element. An absolutely positioned element is
  // clipped only from its containing block up; a fixed one only below a
  // transformed ancestor.
  const makesBlock = (s, fixed) => (!fixed && s.position !== 'static') || s.transform !== 'none' || s.filter !== 'none'
    || s.perspective !== 'none' || /paint|layout|strict|content/.test(s.contain) || /transform|filter/.test(s.willChange)
    || (s.containerType && s.containerType !== 'normal');
  const clippersCache = new Map();
  function clippersOf(el) {
    if (clippersCache.has(el)) return clippersCache.get(el);
    const out = [];
    let mode = el.namespaceURI === SVG ? 'static' : style(el).position;
    for (let p = el.parentElement; p && p !== doc.body && p !== doc.documentElement; p = p.parentElement) {
      if (p.namespaceURI === SVG && p.localName !== 'svg') continue;
      if (p.namespaceURI === SVG && p.localName === 'svg') continue; // SVG drawing is checked against its viewBox below
      const s = style(p);
      if (mode === 'fixed' && !makesBlock(s, true)) continue;
      if (mode === 'absolute' && !makesBlock(s, false)) continue;
      mode = s.position;
      const c = clipBox(p);
      if (c) out.push(c);
    }
    clippersCache.set(el, out);
    return out;
  }

  // Checks one painted rectangle against everything that clips its element.
  function check(kind, el, rect, tolerance, extra) {
    if (!(rect.r > rect.l || rect.b > rect.t)) return;
    for (const c of clippersOf(el)) {
      const b = c.box;
      // Fully outside: hidden on purpose, and nothing further up can show it.
      if ((c.x && (rect.r <= b.l || rect.l >= b.r)) || (c.y && (rect.b <= b.t || rect.t >= b.b))) return;
      if (kind === 'text' && c.ellipsis) continue;
      const cut = {
        left: c.x ? b.l - rect.l : 0, right: c.x ? rect.r - b.r : 0,
        top: c.y ? b.t - rect.t : 0, bottom: c.y ? rect.b - b.b : 0,
      };
      const [side, px] = Object.entries(cut).sort((a, z) => z[1] - a[1])[0];
      if (px > tolerance) {
        issues.push({ kind, side, px: Math.round(px * 10) / 10, el, clipper: c.el, ...extra });
        return;
      }
    }
  }

  // Ink of a run of text: canvas metrics for the string in the element's font.
  function ink(textNode, s) {
    let text = textNode.data.replace(/\s+/g, ' ').trim();
    if (s.textTransform === 'uppercase') text = text.toUpperCase();
    else if (s.textTransform === 'lowercase') text = text.toLowerCase();
    ctx.font = `${s.fontStyle} ${s.fontWeight} ${s.fontSize} ${s.fontFamily}`;
    ctx.letterSpacing = s.letterSpacing === 'normal' ? '0px' : s.letterSpacing;
    return ctx.measureText(text);
  }

  const els = [...doc.body.querySelectorAll('*')];
  for (const el of els) {
    if (skipped(el)) continue;
    const isSvg = el.namespaceURI === SVG;
    if (isSvg && el.localName !== 'svg') continue;
    const s = style(el);
    const r = el.getBoundingClientRect();
    if (!r.width && !r.height) continue;
    const k = scaleOf(el, r);
    const box = { l: r.left, t: r.top, r: r.right, b: r.bottom };
    const where = {};

    // Borders, backgrounds and replaced content (images, icons, fields).
    const borders = ['Top', 'Right', 'Bottom', 'Left'].some((e) => parseFloat(s[`border${e}Width`]) > 0 && s[`border${e}Style`] !== 'none' && !/rgba\(.*, 0\)$|transparent/.test(s[`border${e}Color`]));
    const fill = !/rgba\(.*, 0\)$|transparent/.test(s.backgroundColor) || s.backgroundImage !== 'none';
    const replaced = /^(img|svg|canvas|video|iframe|input|select|textarea|progress|meter)$/.test(el.localName);
    if (borders || fill || replaced) check('box', el, box, boxTol, where);

    // Outlines that are always on (selected and showcased focus states).
    if (s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) > 0) {
      const o = (parseFloat(s.outlineWidth) + parseFloat(s.outlineOffset)) * k;
      check('outline', el, { l: box.l - o, t: box.t - o, r: box.r + o, b: box.b + o }, tol, where);
    }

    // Outer shadows: the offset, the spread and the darker half of the blur.
    if (s.boxShadow && s.boxShadow !== 'none') {
      for (const sh of s.boxShadow.split(/,(?![^(]*\))/)) {
        if (/inset/.test(sh) || /rgba\([^)]*,\s*0\)/.test(sh)) continue;
        const [x = 0, y = 0, blur = 0, spread = 0] = (sh.replace(/rgba?\([^)]*\)/, '').match(/-?[\d.]+px/g) || []).map(parseFloat);
        const reach = (off) => Math.max(0, spread + blur / 2 + off) * k;
        const sr = { l: box.l - reach(-x), r: box.r + reach(x), t: box.t - reach(-y), b: box.b + reach(y) };
        if (sr.l < box.l - 0.01 || sr.r > box.r + 0.01 || sr.t < box.t - 0.01 || sr.b > box.b + 0.01) check('shadow', el, sr, tol, where);
      }
    }

    // Text: every visible run of text directly in this element.
    if (!isSvg && !/rgba\(.*, 0\)$|transparent/.test(s.color)) {
      for (const n of el.childNodes) {
        if (n.nodeType !== 3 || !n.data.trim()) continue;
        // The run without the spaces around it, so its box matches the measured string.
        const range = doc.createRange();
        const lead = n.data.length - n.data.trimStart().length;
        range.setStart(n, lead);
        range.setEnd(n, n.data.trimEnd().length);
        const rects = [...range.getClientRects()].filter((q) => q.width > 0 && q.height > 0);
        if (!rects.length) continue;
        const m = ink(n, s);
        const ls = s.letterSpacing === 'normal' ? 0 : parseFloat(s.letterSpacing);
        if (rects.length === 1 && m.width > 0) {
          // One line: exact ink from the metrics, scaled to the line's box.
          const q = rects[0], f = q.width / m.width;
          const base = q.top + m.fontBoundingBoxAscent * f;
          check('text', el, {
            l: q.left - m.actualBoundingBoxLeft * f, r: q.left + m.actualBoundingBoxRight * f,
            t: base - m.actualBoundingBoxAscent * f, b: base + m.actualBoundingBoxDescent * f,
          }, tol, { text: n.data.trim().slice(0, 40) });
        } else {
          // Several lines: each line's box, less trailing letter spacing,
          // and the tallest glyphs' ink up and down.
          const f = q0(rects).height / (m.fontBoundingBoxAscent + m.fontBoundingBoxDescent || 1);
          for (const q of rects) {
            const base = q.top + m.fontBoundingBoxAscent * f;
            check('text', el, {
              l: q.left, r: q.right - ls * k,
              t: base - m.actualBoundingBoxAscent * f, b: base + m.actualBoundingBoxDescent * f,
            }, tol, { text: n.data.trim().slice(0, 40) });
          }
        }
      }
    }

    // SVG drawing past its own viewBox (an <svg> clips to it unless overflow is visible).
    if (el.localName === 'svg' && s.overflow !== 'visible') {
      const vb = el.viewBox && el.viewBox.baseVal;
      const pr = { l: box.l + parseFloat(s.paddingLeft) * k + parseFloat(s.borderLeftWidth) * k, t: box.t + parseFloat(s.paddingTop) * k + parseFloat(s.borderTopWidth) * k };
      pr.r = box.r - parseFloat(s.paddingRight) * k - parseFloat(s.borderRightWidth) * k;
      pr.b = box.b - parseFloat(s.paddingBottom) * k - parseFloat(s.borderBottomWidth) * k;
      for (const g of el.querySelectorAll(GEOMETRY)) {
        if (g.closest(HIDDEN_SVG) || g.closest('svg') !== el || g.closest('[data-clip-ok]')) continue;
        const gs = style(g);
        if (gs.display === 'none' || gs.visibility === 'hidden') continue;
        const gr = g.getBoundingClientRect();
        if (!gr.width && !gr.height) continue;
        const m = g.getScreenCTM && g.getScreenCTM();
        const unit = m ? Math.hypot(m.a, m.b) : 1;
        const hw = gs.stroke && gs.stroke !== 'none' && parseFloat(gs.strokeWidth) > 0
          ? (parseFloat(gs.strokeWidth) / 2) * (gs.vectorEffect === 'non-scaling-stroke' ? 1 : unit) : 0;
        const q = { l: gr.left - hw, t: gr.top - hw, r: gr.right + hw, b: gr.bottom + hw };
        const cut = Math.max(pr.l - q.l, pr.t - q.t, q.r - pr.r, q.b - pr.b);
        // Fully outside the viewBox: drawn off-canvas on purpose.
        if (q.r <= pr.l || q.l >= pr.r || q.b <= pr.t || q.t >= pr.b) continue;
        if (cut > tol) {
          issues.push({ kind: 'svg', px: Math.round(cut * 10) / 10, units: vb && vb.width ? Math.round((cut / unit) * 100) / 100 : null, el: g, clipper: el });
        }
      }
    }
  }

  // Focus rings: focus each control the way a keyboard would and measure the ring.
  if (opts.focus !== false) {
    const active = doc.activeElement;
    for (const el of doc.body.querySelectorAll(FOCUSABLE)) {
      if (skipped(el) || el.disabled) continue;
      const r0 = el.getBoundingClientRect();
      if (!r0.width || !r0.height) continue;
      try { el.focus({ preventScroll: true, focusVisible: true }); } catch { continue; }
      if (doc.activeElement !== el || !el.matches(':focus-visible')) continue;
      const s = style(el);
      const r = el.getBoundingClientRect();
      const k = scaleOf(el, r);
      let o = 0;
      if (s.outlineStyle !== 'none') o = Math.max(o, parseFloat(s.outlineWidth) + parseFloat(s.outlineOffset));
      for (const sh of (s.boxShadow === 'none' ? [] : s.boxShadow.split(/,(?![^(]*\))/))) {
        if (/inset/.test(sh)) continue;
        const v = (sh.replace(/rgba?\([^)]*\)/, '').match(/-?[\d.]+px/g) || []).map(parseFloat);
        o = Math.max(o, (v[3] || 0) + Math.max(Math.abs(v[0] || 0), Math.abs(v[1] || 0)));
      }
      if (o > 0) check('focus', el, { l: r.left - o * k, t: r.top - o * k, r: r.right + o * k, b: r.bottom + o * k }, tol, {});
      el.blur();
    }
    if (active && active.focus) active.focus({ preventScroll: true });
  }

  return issues.map((i) => ({ ...i, path: describe(i.el), clipperPath: i.clipper && i.clipper !== i.el ? describe(i.clipper) : null }));
}

function q0(rects) { return rects.reduce((a, q) => (q.height > a.height ? q : a), rects[0]); }

// A short CSS path for a report: tag.class:nth-of-type up to a few levels.
export function describe(el) {
  const parts = [];
  for (let e = el; e && e.localName !== 'body' && parts.length < 4; e = e.parentElement) {
    let p = e.localName;
    const cls = [...(e.classList || [])].slice(0, 2).join('.');
    if (cls) p += `.${cls}`;
    const sib = e.parentElement ? [...e.parentElement.children].filter((c) => c.localName === e.localName) : [];
    if (sib.length > 1) p += `:nth-of-type(${sib.indexOf(e) + 1})`;
    parts.unshift(p);
  }
  return parts.join(' > ');
}
