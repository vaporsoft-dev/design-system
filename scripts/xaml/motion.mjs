// CSS transforms and @keyframes animations for the XAML snippets.
//
// A static transform becomes a RenderTransform (Avalonia reads the CSS
// syntax; WPF gets the matrix). An animation becomes a style animation on
// Avalonia and a storyboard started on Loaded on WPF, with the keyframes of
// the CSS: opacity, transform, and a background that changes colour (drawn
// as a second layer that fades in and out, so both colours follow the theme).

import { computed, keyframes, px } from './css.mjs';
import { brushKey } from './resources.mjs';
import { WebOnly } from './errors.mjs';

const num = (n) => String(Math.round(n * 10000) / 10000);
const PAGE = [{ tag: 'html', cls: [] }, { tag: 'body', cls: [] }];

// ---------- transforms ----------

/**
 * transform: "translate(-50%,-50%) rotate(45deg) scale(.9)" ->
 *   { ops: [{ f: 'translate', x, y } | { f: 'rotate', deg } | { f: 'scale', x, y }], shiftX, shiftY }
 * Percentage translates are a share of the element's own size: they come
 * back as shiftX and shiftY (pct) when there are no other operations before them.
 */
export function parseTransform(v, size = {}) {
  const ops = [];
  let shiftX = null, shiftY = null;
  if (!v || v === 'none') return { ops, shiftX, shiftY };
  for (const m of v.matchAll(/(\w+)\(([^)]*)\)/g)) {
    const f = m[1], args = m[2].split(/[\s,]+/).filter(Boolean);
    const len = (a, of) => {
      if (a == null) return 0;
      if (a.endsWith('%')) {
        if (size[of] != null) return (parseFloat(a) / 100) * size[of];
        return { pct: parseFloat(a) };
      }
      const p = px(a);
      if (p == null) throw new WebOnly(`uses a transform the XAML can't match (${m[0]})`);
      return p;
    };
    if (f === 'translate' || f === 'translateX' || f === 'translateY') {
      const x = f === 'translateY' ? 0 : len(args[0], 'w'), y = f === 'translateX' ? 0 : len(f === 'translateY' ? args[0] : args[1], 'h');
      if (typeof x === 'object' || typeof y === 'object') {
        if (ops.length) throw new WebOnly(`moves by a share of its size after another transform (${v})`);
        if (typeof x === 'object') shiftX = `${num(x.pct)}%`;
        if (typeof y === 'object') shiftY = `${num(y.pct)}%`;
        const rx = typeof x === 'object' ? 0 : x, ry = typeof y === 'object' ? 0 : y;
        if (rx || ry) ops.push({ f: 'translate', x: rx, y: ry });
        continue;
      }
      ops.push({ f: 'translate', x, y });
    } else if (f === 'rotate') {
      const d = /^(-?[\d.]+)(deg|turn|rad)?$/.exec(args[0]);
      if (!d) throw new WebOnly(`uses a transform the XAML can't match (${m[0]})`);
      ops.push({ f: 'rotate', deg: d[2] === 'turn' ? d[1] * 360 : d[2] === 'rad' ? (d[1] * 180) / Math.PI : +d[1] });
    } else if (f === 'scale' || f === 'scaleX' || f === 'scaleY') {
      const a = parseFloat(args[0]), b = args[1] != null ? parseFloat(args[1]) : a;
      ops.push({ f: 'scale', x: f === 'scaleY' ? 1 : a, y: f === 'scaleX' ? 1 : f === 'scaleY' ? a : b });
    } else throw new WebOnly(`uses a transform the XAML can't match (${m[0]})`);
  }
  return { ops, shiftX, shiftY };
}

// Avalonia reads the CSS syntax.
const avTransform = (ops) =>
  ops.map((o) => (o.f === 'translate' ? `translate(${num(o.x)}px,${num(o.y)}px)` : o.f === 'rotate' ? `rotate(${num(o.deg)}deg)` : `scale(${num(o.x)},${num(o.y)})`)).join(' ') || 'none';

// WPF: the operations multiplied into one matrix (CSS applies them right to left).
function matrix(ops) {
  let m = [1, 0, 0, 1, 0, 0];
  const mul = (a, b) => [a[0] * b[0] + a[2] * b[1], a[1] * b[0] + a[3] * b[1], a[0] * b[2] + a[2] * b[3], a[1] * b[2] + a[3] * b[3], a[0] * b[4] + a[2] * b[5] + a[4], a[1] * b[4] + a[3] * b[5] + a[5]];
  for (const o of ops) {
    const r = (o.deg * Math.PI) / 180;
    const t = o.f === 'translate' ? [1, 0, 0, 1, o.x, o.y] : o.f === 'rotate' ? [Math.cos(r), Math.sin(r), -Math.sin(r), Math.cos(r), 0, 0] : [o.x, 0, 0, o.y, 0, 0];
    m = mul(m, t);
  }
  return m.map(num).join(',');
}

// transform-origin as a share of the box (CSS defaults to the centre).
function origin(v) {
  const k = { left: 0, top: 0, center: 0.5, right: 1, bottom: 1 };
  const p = (v || 'center').split(/\s+/).map((x) => (x in k ? k[x] : x.endsWith('%') ? parseFloat(x) / 100 : null));
  if (p.some((x) => x == null)) throw new WebOnly(`turns around a point the XAML can't match (${v})`);
  if (p.length === 1) p.push(0.5);
  return p;
}

/** RenderTransform attributes for a static transform. */
export function transformAttrs(ops, cs) {
  if (!ops.length) return {};
  const [ox, oy] = origin(cs.get('transform-origin'));
  return {
    RenderTransform: { av: avTransform(ops), wpf: matrix(ops) },
    RenderTransformOrigin: { av: ox === 0.5 && oy === 0.5 ? null : `${num(ox * 100)}%,${num(oy * 100)}%`, wpf: `${num(ox)},${num(oy)}` },
  };
}

// ---------- animations ----------

const seconds = (v) => (/ms$/.test(v) ? parseFloat(v) / 1000 : parseFloat(v));
const span = (s) => {
  const t = Math.max(0, s);
  const h = Math.floor(t / 3600), m = Math.floor((t % 3600) / 60), sec = t % 60;
  return `${h}:${String(m).padStart(2, '0')}:${num(sec).padStart(sec < 10 ? 1 : 2, '0')}`;
};
const EASE = {
  ease: [0.25, 0.1, 0.25, 1], 'ease-in': [0.42, 0, 1, 1], 'ease-out': [0, 0, 0.58, 1], 'ease-in-out': [0.42, 0, 0.58, 1],
};

/** The animation shorthand and longhands, read as one object. */
function readAnimation(cs) {
  const short = cs.get('animation') || '';
  if (short.split(/,(?![^(]*\))/).length > 1) throw new WebOnly('runs several animations at once');
  const w = short.split(/\s+(?![^(]*\))/).filter(Boolean);
  const times = w.filter((x) => /^-?[\d.]+m?s$/.test(x));
  const timing = w.find((x) => /^(linear|ease|ease-in|ease-out|ease-in-out|steps\(|cubic-bezier\()/.test(x));
  const count = w.find((x) => x === 'infinite' || /^\d+(\.\d+)?$/.test(x));
  const dir = w.find((x) => /^(normal|reverse|alternate|alternate-reverse)$/.test(x));
  const fill = w.find((x) => /^(none|forwards|backwards|both)$/.test(x));
  const name = cs.get('animation-name') || w.find((x) => !times.includes(x) && x !== timing && x !== count && x !== dir && x !== fill && !/^(running|paused)$/.test(x));
  return {
    name,
    duration: seconds(cs.get('animation-duration') || times[0] || '0s'),
    delay: seconds(cs.get('animation-delay') || times[1] || '0s'),
    timing: cs.get('animation-timing-function') || timing || 'ease',
    count: cs.get('animation-iteration-count') || count || '1',
    direction: cs.get('animation-direction') || dir || 'normal',
    fill: cs.get('animation-fill-mode') || fill || 'none',
  };
}

// A keyframe value with var() read in the element's own context.
function valueIn(path, prop, value, theme) {
  if (!/var\(/.test(value)) return value;
  const probe = prop === 'background' || prop === 'background-color' ? 'outline-color' : prop;
  const e = path.at(-1);
  return computed([...PAGE, ...path.slice(0, -1), { ...e, style: `${e.style || ''};${probe}:${value}` }], { theme })[probe];
}

/**
 * The animation of an element, ready for the writer, or null when it has
 * none. path is the element's path (for var() in keyframes), size its px
 * size when known (for % translates). Returns { anim, colourLayer }:
 * colourLayer, when the animation changes the background colour, is the
 * second colour to put over the element and fade.
 */
export function animationOf(cs, path, size, kind) {
  const A = readAnimation(cs);
  if (!A.name || A.name === 'none' || !A.duration) return null;
  const frames = keyframes(A.name);
  if (!frames) throw new WebOnly(`runs an animation (${A.name}) the stylesheet doesn't define`);
  const steps = /^steps\(/.test(A.timing);
  if (steps && !/^steps\(1(,\s*(end|jump-end))?\)$/.test(A.timing)) throw new WebOnly(`steps an animation the XAML can't match (${A.timing})`);
  const bez = /^cubic-bezier\(([^)]*)\)$/.exec(A.timing)?.[1].split(',').map(Number) ?? EASE[A.timing] ?? null;

  // Each animated property: frames [{ at, value }], with the element's own
  // value where the CSS leaves the first or last frame out.
  const props = {};
  for (const f of frames) for (const [p, v] of Object.entries(f.decls)) {
    // The background shorthand reads as its colour; an image left at none doesn't change.
    if (p === 'background' && 'background-color' in f.decls) continue;
    if (p === 'background-image' && v === 'none') continue;
    (props[p] ??= []).push({ at: f.at, value: v });
  }
  const tracks = [];
  let colourLayer = null;
  for (const [p, list] of Object.entries(props)) {
    const own = p === 'opacity' ? cs.get('opacity') ?? '1' : p === 'transform' ? cs.get('transform') ?? 'none' : cs.get(p === 'background' ? 'background-color' : p);
    if (list[0].at > 0) list.unshift({ at: 0, value: own, own: true });
    if (list.at(-1).at < 1) list.push({ at: 1, value: own, own: true });
    if (p === 'opacity') tracks.push({ prop: 'Opacity', frames: list.map((f) => ({ at: f.at, value: num(parseFloat(f.value)) })) });
    else if (p === 'transform') {
      const parsed = list.map((f) => ({ at: f.at, ops: parseTransform(f.value, size).ops }));
      tracks.push({ prop: 'RenderTransform', frames: parsed.map((f) => ({ at: f.at, value: avTransform(f.ops), ops: f.ops })) });
    } else if (p === 'background' || p === 'background-color') {
      // Two colours: the element keeps its own, or the one it spends the most
      // time in; the other is a layer over it that shows when the CSS shows it.
      const bg = (theme) => cs[theme]['background-color'];
      const keys = list.map((f) => (f.own ? brushKey(bg('light'), bg('dark'), `${kind}.Anim`) : brushKey(valueIn(path, p, f.value, 'light'), valueIn(path, p, f.value, 'dark'), `${kind}.Anim`)));
      const distinct = [...new Set(keys)];
      if (distinct.length > 2 || keys.includes(undefined)) throw new WebOnly('animates its background through more than two colours');
      if (distinct.length === 2) {
        const time = (k) => list.reduce((s, f, i) => s + (keys[i] === k && i < list.length - 1 ? list[i + 1].at - f.at : 0), 0);
        const rest = brushKey(bg('light'), bg('dark'), `${kind}.Anim`);
        const base = distinct.includes(rest) ? rest : distinct.reduce((a, b) => (time(a) >= time(b) ? a : b));
        const top = distinct.find((k) => k !== base);
        colourLayer = { base, top, frames: list.map((f, i) => ({ at: f.at, value: keys[i] === top ? '1' : '0' })) };
      }
    } else throw new WebOnly(`animates ${p}, which the XAML can't match`);
  }
  if (!tracks.length && !colourLayer) return null;
  // steps(1, end): each value holds until the next frame.
  const hold = (fr) => {
    if (!steps) return fr;
    const out = [];
    fr.forEach((f, i) => {
      out.push(f);
      const next = fr[i + 1];
      if (next && next.at - f.at > 0.0002) out.push({ ...f, at: next.at - 0.0001 });
    });
    return out;
  };
  for (const t of tracks) t.frames = hold(t.frames);
  if (colourLayer) colourLayer.frames = hold(colourLayer.frames);
  return {
    anim: { tracks, ...A, steps, bez },
    colourLayer: colourLayer && { ...colourLayer, anim: { tracks: [{ prop: 'Opacity', frames: colourLayer.frames }], ...A, steps, bez } },
  };
}

// ---------- writing ----------

// A transform track as separate scale, rotation and translation tracks
// (both frameworks animate the parts of a TransformGroup).
function transformParts(frames) {
  const parts = frames.map((f) => {
    const n = (k) => f.ops.filter((o) => o.f === k).length;
    if (n('scale') > 1 || n('rotate') > 1 || n('translate') > 1) throw new WebOnly("animates a transform the XAML can't match");
    const s = f.ops.find((o) => o.f === 'scale') || { x: 1, y: 1 }, r = f.ops.find((o) => o.f === 'rotate') || { deg: 0 }, t = f.ops.find((o) => o.f === 'translate') || { x: 0, y: 0 };
    return { at: f.at, s, r, t };
  });
  const out = [];
  const track = (i, type, prop, get) => {
    const fr = parts.map((x) => ({ at: x.at, value: num(get(x)) }));
    if (new Set(fr.map((f) => f.value)).size > 1) out.push({ i, type, prop, frames: fr });
  };
  track(0, 'ScaleTransform', 'ScaleX', (x) => x.s.x);
  track(0, 'ScaleTransform', 'ScaleY', (x) => x.s.y);
  track(1, 'RotateTransform', 'Angle', (x) => x.r.deg);
  track(2, 'TranslateTransform', 'X', (x) => x.t.x);
  track(2, 'TranslateTransform', 'Y', (x) => x.t.y);
  return out;
}

const groupLines = (type, p) => [`${p(0)}<${type}.RenderTransform>`, `${p(1)}<TransformGroup>`, `${p(2)}<ScaleTransform/>`, `${p(2)}<RotateTransform/>`, `${p(2)}<TranslateTransform/>`, `${p(1)}</TransformGroup>`, `${p(0)}</${type}.RenderTransform>`];

let serial = 0;
export const resetMotion = () => { serial = 0; };

/** Avalonia: the class the element takes and the <X.Styles> block. */
export function avaloniaAnimation(anim, type, pad) {
  const cls = `vs-anim${++serial}`;
  const p = (n) => pad + '  '.repeat(n);
  const attrs = [`Duration="${span(anim.duration)}"`];
  if (anim.delay) attrs.push(`Delay="${span(anim.delay)}"`);
  if (anim.count === 'infinite') attrs.push('IterationCount="INFINITE"');
  else if (anim.count !== '1') attrs.push(`IterationCount="${anim.count}"`);
  if (/alternate/.test(anim.direction)) attrs.push('PlaybackDirection="Alternate"');
  if (/reverse/.test(anim.direction) && !/alternate/.test(anim.direction)) attrs.push('PlaybackDirection="Reverse"');
  const fill = { forwards: 'Forward', backwards: 'Backward', both: 'Both' }[anim.fill];
  if (fill) attrs.push(`FillMode="${fill}"`);
  const lines = [`${p(0)}<${type}.Styles>`, `${p(1)}<Style Selector="${type.replace(":", "|")}.${cls}">`, `${p(2)}<Style.Animations>`, `${p(3)}<Animation ${attrs.join(' ')}>`];
  if (!anim.steps && anim.bez) lines.push(`${p(4)}<Animation.Easing>`, `${p(5)}<SplineEasing X1="${anim.bez[0]}" Y1="${anim.bez[1]}" X2="${anim.bez[2]}" Y2="${anim.bez[3]}"/>`, `${p(4)}</Animation.Easing>`);
  const tracks = anim.tracks.flatMap((t) => (t.prop === 'RenderTransform' ? transformParts(t.frames).map((x) => ({ prop: `${x.type}.${x.prop}`, frames: x.frames })) : [t]));
  // Avalonia 12 holds a property still when its first two keyframes have the
  // same value (a step's held value): nudge the second a hair toward the next.
  for (const t of tracks) {
    const [a, b, c] = t.frames;
    if (a && b && c && a.value === b.value && /^-?[\d.]+$/.test(b.value) && c.value !== b.value)
      t.frames = [a, { ...b, value: num(+b.value + Math.sign(+c.value - +b.value) * 0.0001) }, ...t.frames.slice(2)];
  }
  const cues = [...new Set(tracks.flatMap((t) => t.frames.map((f) => f.at)))].sort((a, b) => a - b);
  for (const at of cues) {
    const setters = tracks.map((t) => t.frames.find((f) => f.at === at) && `${p(5)}<Setter Property="${t.prop}" Value="${t.frames.find((f) => f.at === at).value}"/>`).filter(Boolean);
    lines.push(`${p(4)}<KeyFrame Cue="${num(at * 100)}%">`, ...setters, `${p(4)}</KeyFrame>`);
  }
  lines.push(`${p(3)}</Animation>`, `${p(2)}</Style.Animations>`, `${p(1)}</Style>`, `${p(0)}</${type}.Styles>`);
  const group = anim.tracks.some((t) => t.prop === 'RenderTransform') ? groupLines(type, p) : [];
  return { cls, lines: [...group, ...lines] };
}

/**
 * WPF: a storyboard that starts when the element loads. Transforms are a
 * TransformGroup (scale, rotate, translate) whose parts the keyframes move.
 */
export function wpfAnimation(anim, type, pad) {
  const p = (n) => pad + '  '.repeat(n);
  const kind = anim.steps ? 'Discrete' : anim.bez ? 'Spline' : 'Linear';
  const spline = (k) => (k === 'Spline' ? ` KeySpline="${anim.bez.join(',')}"` : '');
  const repeat = anim.count === 'infinite' ? ' RepeatBehavior="Forever"' : anim.count !== '1' ? ` RepeatBehavior="${anim.count}x"` : '';
  const begin = anim.delay ? ` BeginTime="${span(anim.delay)}"` : '';
  const auto = /alternate/.test(anim.direction) ? ' AutoReverse="True"' : '';
  const hold = /forwards|both/.test(anim.fill) ? '' : ' FillBehavior="Stop"';
  const timeline = (target, frames) => [
    `${p(5)}<DoubleAnimationUsingKeyFrames Storyboard.TargetProperty="${target}" Duration="${span(anim.duration)}"${begin}${repeat}${auto}${hold}>`,
    ...frames.map((f, i) => `${p(6)}<${i === 0 ? 'Discrete' : kind}DoubleKeyFrame KeyTime="${span(f.at * anim.duration)}" Value="${f.value}"${i === 0 ? '' : spline(kind)}/>`),
    `${p(5)}</DoubleAnimationUsingKeyFrames>`,
  ];
  const out = [];
  let group = false;
  for (const t of anim.tracks) {
    if (t.prop === 'Opacity') out.push(...timeline('Opacity', t.frames));
    else {
      group = true;
      for (const x of transformParts(t.frames)) out.push(...timeline(`(UIElement.RenderTransform).(TransformGroup.Children)[${x.i}].(${x.type}.${x.prop})`, x.frames));
    }
  }
  const lines = [
    `${p(0)}<${type}.Triggers>`, `${p(1)}<EventTrigger RoutedEvent="FrameworkElement.Loaded">`, `${p(2)}<BeginStoryboard>`, `${p(3)}<Storyboard>`,
    ...out.map((l) => l.replace(new RegExp(`^${p(5)}`), p(4))),
    `${p(3)}</Storyboard>`, `${p(2)}</BeginStoryboard>`, `${p(1)}</EventTrigger>`, `${p(0)}</${type}.Triggers>`,
  ];
  const transform = group ? groupLines(type, p) : [];
  return { lines: [...transform, ...lines] };
}
