// Writes the converter's node tree as WPF or Avalonia XAML.
//
// Node: { t, a, c, runs, tracks, gap, style }
//   a      attributes: a string, { res } (DynamicResource), { static } (StaticResource),
//          { av } (Avalonia only) or { wpf } (WPF only)
//   runs   TextBlock inlines: [{ text, a }]
//   tracks { cols, rows } grid tracks
//   gap    { Horizontal, Vertical } space between children
//   style  control style classes, e.g. ['btn', 'p']

import { avaloniaAnimation, wpfAnimation } from './motion.mjs';
import { VARIANTS } from './plain.mjs';

// Line breaks in an attribute (code to copy) are written out, or XAML reads them as spaces.
const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/\n/g, '&#10;');
// A literal value that starts with { would read as a markup extension.
const literal = (s) => esc(/^\{/.test(s) ? `{}${s}` : s);

function value(v, fw) {
  if (v == null) return null;
  if (typeof v === 'string') return v;
  if ('av' in v || 'wpf' in v) return value(v[fw === 'avalonia' ? 'av' : 'wpf'], fw);
  if ('res' in v) return `{DynamicResource ${v.res}}`;
  if ('raw' in v) return v.raw;
  if ('static' in v) return `{StaticResource ${v.static}}`;
  return String(v);
}

export const styleKey = (classes) => `Vs.${classes.join('.')}`;

function addMargin(a, side, gap) {
  const cur = (a.Margin || '0').split(',').map(Number);
  const m = cur.length === 1 ? [cur[0], cur[0], cur[0], cur[0]] : cur.length === 2 ? [cur[0], cur[1], cur[0], cur[1]] : cur;
  m[side] += gap;
  a.Margin = m.join(',');
}

// WPF has no Spacing on panels: the gap becomes a margin on each child.
function wpfGaps(n) {
  if (!n.gap || !n.c?.length) return;
  if (n.t === 'StackPanel') {
    const horizontal = n.a.Orientation === 'Horizontal';
    const gap = n.gap[horizontal ? 'Horizontal' : 'Vertical'];
    if (gap) n.c.slice(0, -1).forEach((k) => addMargin((k.a ??= {}), horizontal ? 2 : 3, gap));
  } else if (n.t === 'WrapPanel') {
    // Right and bottom margins on every item give the same gaps when lines wrap.
    for (const k of n.c) {
      if (n.gap.Horizontal) addMargin((k.a ??= {}), 2, n.gap.Horizontal);
      if (n.gap.Vertical) addMargin((k.a ??= {}), 3, n.gap.Vertical);
    }
  } else if (n.t === 'Grid') {
    // A margin takes its room out of the column it stands in: right for a column as wide as its
    // content, but it would cut a box in a column of set width and make shared widths unequal.
    // There the gap is a column of its own.
    const shares = n.tracks?.cols ?? [];
    if (n.gap.Horizontal && (shares.some((w) => /^[\d.]+$/.test(w)) || shares.filter((w) => w.endsWith('*')).length > 1)) {
      n.tracks = { ...n.tracks, cols: shares.flatMap((w, i) => (i ? [String(n.gap.Horizontal), w] : [w])) };
      for (const k of n.c) {
        const col = +(k.a?.['Grid.Column'] || 0), span = +(k.a?.['Grid.ColumnSpan'] || 1);
        if (col) k.a['Grid.Column'] = String(col * 2);
        if (span > 1) k.a['Grid.ColumnSpan'] = String(span * 2 - 1);
      }
      n.gap = { ...n.gap, Horizontal: 0 };
    }
    const cols = n.tracks?.cols?.length || 1, rows = n.tracks?.rows?.length || 1;
    // A * column with nothing in it only pushes the next one away, and needs no gap.
    const filled = new Set(n.c.map((k) => +(k.a?.['Grid.Column'] || 0)));
    for (const k of n.c) {
      const col = +(k.a?.['Grid.Column'] || 0) + +(k.a?.['Grid.ColumnSpan'] || 1) - 1, row = +(k.a?.['Grid.Row'] || 0) + +(k.a?.['Grid.RowSpan'] || 1) - 1;
      if (n.gap.Horizontal && col < cols - 1 && (n.tracks?.cols?.[col + 1] !== '*' || filled.has(col + 1))) addMargin((k.a ??= {}), 2, n.gap.Horizontal);
      if (n.gap.Vertical && row < rows - 1) addMargin((k.a ??= {}), 3, n.gap.Vertical);
    }
  }
}

// Avalonia has an icon control, and its theme styles plain controls: the
// markup says what a thing is and leaves out what it gets by itself.
const ICON_KEY = /^Vs\.(Glyph|File|Folder|Place|App)\.(.+?)(?:-(?:16|20|24|32|48))?$/;
const PLAIN = new Set(['btn', 'cbx', 'rdo', 'iw', 'sel', 'sld', 'swi']);
function avaloniaNode(n) {
  const a = n.a || {};
  const [, set, name] = ICON_KEY.exec(a.Template?.static || a.Template?.res || '') || [];
  if (n.t === 'ContentControl' && name && a.Width === a.Height) {
    const { Template, Width, Height, Focusable, ...rest } = a;
    return { ...n, t: 'vs:Icon', a: { Kind: set === 'Glyph' ? name : `${set.toLowerCase()}/${name}`, ...(Width === '16' ? {} : { Size: Width }), ...rest } };
  }
  const [family, ...rest] = n.style || [];
  if (!PLAIN.has(family)) return n;
  if (family === 'swi') return { ...n, t: 'ToggleSwitch', style: rest };
  if (family === 'iw' && rest[0] === 'area') return { ...n, style: rest.slice(1), a: { AcceptsReturn: 'True', ...a } };
  return { ...n, style: rest.map((c) => VARIANTS[c] || c) };
}

function clone(n) {
  return n && { ...n, a: { ...(n.a || {}) }, c: n.c?.map(clone), runs: n.runs?.map((r) => ({ ...r, a: { ...r.a } })) };
}


const usesVs = (n, fw) =>
  (fw === 'avalonia' ? avaloniaNode(n) : n).t.startsWith('vs:') || Object.values(n.slots?.[fw] || {}).some((k) => usesVs(k, fw)) || Object.entries(n.a || {}).some(([k, v]) => k.startsWith('vs:') && value(v, fw) != null) || (fw === 'wpf' && Object.keys(n.slots?.wpf || {}).length > 0) || (n.c || []).some((k) => usesVs(k, fw));

// A hard-edged opacity mask that keeps one part of the box (clip-path: inset).
function maskLines(m, type, fw, pad) {
  const p = (x, y) => (fw === 'avalonia' ? `${x * 100}%,${y * 100}%` : `${x},${y}`);
  const [start, end] = m.vertical ? [p(0, 0), p(0, 1)] : [p(0, 0), p(1, 0)];
  const [a, b] = m.from ? ['#00000000', '#FF000000'] : ['#FF000000', '#00000000'];
  return [`${pad}  <${type}.OpacityMask>`, `${pad}    <LinearGradientBrush StartPoint="${start}" EndPoint="${end}">`,
    `${pad}      <GradientStop Color="${a}" Offset="0"/>`, `${pad}      <GradientStop Color="${a}" Offset="${m.at}"/>`,
    `${pad}      <GradientStop Color="${b}" Offset="${m.at}"/>`, `${pad}      <GradientStop Color="${b}" Offset="1"/>`,
    `${pad}    </LinearGradientBrush>`, `${pad}  </${type}.OpacityMask>`];
}

export function write(tree, fw, { xmlns = '' } = {}) {
  const lines = [];
  // WPF snippets that need the design system's attached properties declare their namespace.
  if (fw === 'wpf' && usesVs(tree, fw)) xmlns = `${xmlns} xmlns:vs="clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Wpf"`.trim();
  const usesSys = (n) => n.ns?.[fw] === 'sys' || (n.c || []).some(usesSys) || Object.values(n.slots?.[fw] || {}).some(usesSys);
  if (fw === 'wpf' && usesSys(tree)) xmlns = `${xmlns} xmlns:sys="clr-namespace:System;assembly=mscorlib"`.trim();
  if (fw === 'avalonia' && usesVs(tree, fw)) xmlns = `${xmlns} xmlns:vs="urn:vaporsoft"`.trim();
  const emit = (n, depth, isRoot) => {
    n = fw === 'avalonia' ? avaloniaNode(clone(n)) : clone(n);
    if (fw === 'wpf') wpfGaps(n);
    const pad = '  '.repeat(depth);
    const attrs = [];
    if (isRoot && xmlns) attrs.push(xmlns);
    // Animations and masks are property elements: <Border.Styles>, <Border.Triggers>, <Border.OpacityMask>.
    const props = [];
    let animClass = null;
    if (n.anim && fw === 'avalonia') { const r = avaloniaAnimation(n.anim, n.t, pad + '  '); animClass = r.cls; props.push(...r.lines); }
    if (n.anim && fw === 'wpf') {
      props.push(...wpfAnimation(n.anim, n.t, pad + '  ').lines);
    }
    // An animated transform is a TransformGroup the keyframes move; it replaces the static one.
    if (n.anim?.tracks.some((t) => t.prop === 'RenderTransform')) {
      delete n.a.RenderTransform;
      if (fw === 'wpf') n.a.RenderTransformOrigin = '0.5,0.5';
    }
    if (n.mask) props.push(...maskLines(n.mask, n.t, fw, pad));
    const classes = [...(fw === 'avalonia' ? n.style || [] : []), ...(animClass ? [animClass] : [])];
    if (classes.length) attrs.push(`Classes="${classes.join(' ')}"`);
    if (fw === 'wpf' && n.style?.length) attrs.push(`Style="{StaticResource ${styleKey(n.style)}}"`);
    if (fw === 'avalonia' && n.gap) {
      if (n.t === 'StackPanel') {
        const g = n.gap[n.a.Orientation === 'Horizontal' ? 'Horizontal' : 'Vertical'];
        if (g) attrs.push(`Spacing="${g}"`);
      } else if (n.t === 'WrapPanel') {
        if (n.gap.Horizontal) attrs.push(`ItemSpacing="${n.gap.Horizontal}"`);
        if (n.gap.Vertical) attrs.push(`LineSpacing="${n.gap.Vertical}"`);
      } else if (n.t === 'Grid') {
        if (n.gap.Horizontal && n.tracks?.cols) attrs.push(`ColumnSpacing="${n.gap.Horizontal}"`);
        if (n.gap.Vertical && n.tracks?.rows) attrs.push(`RowSpacing="${n.gap.Vertical}"`);
      }
    }
    if (fw === 'avalonia' && n.tracks?.cols) attrs.push(`ColumnDefinitions="${n.tracks.cols.join(',')}"`);
    if (fw === 'avalonia' && n.tracks?.rows) attrs.push(`RowDefinitions="${n.tracks.rows.join(',')}"`);
    const { Raise, ...own } = n.a || {};
    if (fw === 'wpf' && n.t === 'TextBlock' && own.LineHeight) {
      own.LineStackingStrategy = 'BlockLineHeight';
      if (Raise) own.RenderTransform ??= Raise;
    }
    let text = null;
    if (n.t === 'TextBlock' && n.runs?.length === 1 && !Object.keys(n.runs[0].a).length) text = n.runs[0].text;
    if (text != null) attrs.push(`Text="${literal(text)}"`);
    for (const [k, v] of Object.entries(own)) {
      const out = value(v, fw);
      if (out != null) attrs.push(`${k}="${typeof v === 'string' ? literal(out) : esc(out)}"`);
    }
    const body = [];
    if (fw === 'wpf' && n.tracks?.cols) body.push(`${pad}  <Grid.ColumnDefinitions>`, ...n.tracks.cols.map((w) => `${pad}    <ColumnDefinition Width="${w}"/>`), `${pad}  </Grid.ColumnDefinitions>`);
    if (fw === 'wpf' && n.tracks?.rows) body.push(`${pad}  <Grid.RowDefinitions>`, ...n.tracks.rows.map((h) => `${pad}    <RowDefinition Height="${h}"/>`), `${pad}  </Grid.RowDefinitions>`);
    let inline = null;
    if (n.t === 'TextBlock' && text == null && n.runs) {
      // Runs on one line: whitespace between them would add spaces.
      inline = n.runs
        .filter((r) => r.text)
        .map((r) => {
          const ra = Object.entries(r.a).map(([k, v]) => [k, value(v, fw)]).filter(([, v]) => v != null).map(([k, v]) => ` ${k}="${esc(v)}"`).join('');
          return `<Run Text="${literal(r.text)}"${ra}/>`;
        })
        .join('');
    }
    if (n.content != null) attrs.push(`Content="${literal(n.content)}"`);
    // A plain value in an items list: <x:String>Design</x:String>.
    if (n.text != null && n.ns) { lines.push(`${pad}<${n.ns[fw]}:${n.t}>${esc(n.text)}</${n.ns[fw]}:${n.t}>`); return; }
    const open = `${pad}<${n.t}${attrs.length ? ' ' + attrs.join(' ') : ''}`;
    if (inline && !props.length) {
      lines.push(`${open}>${inline}</${n.t}>`);
    } else if (body.length || n.c?.length || n.slots || props.length || inline) {
      lines.push(open + '>');
      lines.push(...body);
      lines.push(...props);
      if (inline) lines.push(`${pad}  ${inline}`);
      // Content slots as property elements: <TextBox.InnerLeftContent>, <vs:Vs.Leading>.
      for (const [prop, child] of Object.entries(n.slots?.[fw] || {})) {
        lines.push(`${pad}  <${prop}>`);
        emit(child, depth + 2, false);
        lines.push(`${pad}  </${prop}>`);
      }
      for (const k of n.c || []) emit(k, depth + 1, false);
      lines.push(`${pad}</${n.t}>`);
    } else {
      lines.push(open + '/>');
    }
  };
  emit(tree, 0, true);
  return lines.join('\n') + '\n';
}
