// Interactive controls: how snippet markup maps to a XAML control, and the
// WPF and Avalonia styles that make that control look like the CSS.
//
// Every value in the styles is read from the CSS (css.mjs) for each class
// combination and state, so the themes follow css/src on every build. Only
// the control templates (which XAML parts draw what) are written here.

import { classes, elements, textOf } from './html.mjs';
import { computed, insetEdges, px } from './css.mjs';
import { brushKey, fontKey, fontWeight } from './resources.mjs';
import { styleKey } from './writer.mjs';
import { WebOnly } from './errors.mjs';
import { styleOf, JS_STATES } from './convert.mjs';
import { readFileSync } from 'node:fs';
import { absolutize, transformSegs, toXamlPath } from './svg.mjs';

const fmt = (n) => String(Math.round(n * 100) / 100);
const PAGE_PATH_EARLY = [{ tag: 'html' }, { tag: 'body' }];
const product = (axes) => axes.reduce((acc, axis) => acc.flatMap((c) => [c, ...axis.map((v) => [...c, v])]), [[]]);

// ---------- CSS -> control properties ----------

const joinSides = (v) => (v.every((x) => x === v[0]) ? fmt(v[0]) : v.map(fmt).join(','));

function sides(cs, kind) {
  return joinSides(['left', 'top', 'right', 'bottom'].map((s) =>
    kind === 'border' ? (/none|hidden/.test(cs[`border-${s}-style`] || 'none') ? 0 : px(cs[`border-${s}-width`]) ?? 0) : px(cs[`${kind}-${s}`]) ?? 0,
  ));
}

/** Control properties for one class combination and state, both themes. */
function boxProps(path, state, name) {
  const L = computed(path, { theme: 'light', state });
  const D = computed(path, { theme: 'dark', state });
  const p = {};
  const filter = L.filter ? { light: L.filter, dark: D.filter } : null;
  const b = (prop, part, f) => {
    const k = brushKey(L[prop], D[prop], `${name}.${part}`, f);
    return k ? { res: k } : k === null ? 'Transparent' : undefined;
  };
  p.Background = b('background-color', 'Background', filter);
  // The colour of the first side that is drawn (a lone border-left still counts).
  const drawn = ['top', 'left', 'bottom', 'right'].filter((sd) => (px(L[`border-${sd}-width`]) ?? 0) > 0 && !/none|hidden/.test(L[`border-${sd}-style`] || 'none'));
  const visible = (sd) => !/^transparent$|rgba\([^)]*,\s*0\)$/.test(L[`border-${sd}-color`] || '');
  const side = drawn.find(visible) || drawn[0] || 'top';
  p.BorderBrush = b(`border-${side}-color`, 'Border', filter);
  p.BorderThickness = sides(L, 'border');
  p.Foreground = b('color', 'Text');
  p.Padding = sides(L, 'padding');
  // One brush per control: sides drawn in another colour than the chosen one
  // (often transparent, keeping room) become padding of the same width.
  const widths = ['left', 'top', 'right', 'bottom'].map((sd) => (/none|hidden/.test(L[`border-${sd}-style`] || 'none') ? 0 : px(L[`border-${sd}-width`]) ?? 0));
  const odd = ['left', 'top', 'right', 'bottom'].map((sd, i) => widths[i] > 0 && L[`border-${sd}-color`] !== L[`border-${side}-color`]);
  if (odd.some(Boolean)) {
    const pad = ['left', 'top', 'right', 'bottom'].map((sd, i) => (px(L[`padding-${sd}`]) ?? 0) + (odd[i] ? widths[i] : 0));
    p.BorderThickness = joinSides(widths.map((w, i) => (odd[i] ? 0 : w)));
    p.Padding = joinSides(pad);
  }
  // Inset edges (a tab's underline, a ring) draw like a border when there is none.
  const edge = p.BorderThickness === '0' && insetEdges(L['box-shadow']);
  if (edge) {
    const dark = insetEdges(D['box-shadow']);
    const k = brushKey(edge.color, (dark || edge).color, `${name}.Border`);
    if (k) {
      p.BorderBrush = { res: k };
      p.BorderThickness = joinSides(edge.sides);
      // The shadow takes no room, the border does: a one-sided edge would
      // push the content off centre, so the opposite side gets the same room.
      const pad = ['left', 'top', 'right', 'bottom'].map((sd) => px(L[`padding-${sd}`]) ?? 0);
      edge.sides.forEach((n, i) => { pad[(i + 2) % 4] += Math.max(0, n - edge.sides[(i + 2) % 4]); });
      p.Padding = joinSides(pad);
    }
  }
  const h = px(L.height) ?? px(L['min-height']);
  if (h != null) p.Height = fmt(h);
  const w = px(L.width);
  if (w != null) p.Width = fmt(w);
  const font = fontKey(L['font-family']);
  if (font) p.FontFamily = { res: font };
  if (px(L['font-size']) != null) p.FontSize = fmt(px(L['font-size']));
  if (fontWeight(L['font-weight'])) p.FontWeight = fontWeight(L['font-weight']);
  const ls = L['letter-spacing'];
  if (ls && ls !== 'normal') p.LetterSpacing = { av: fmt(ls.endsWith('em') ? parseFloat(ls) * (px(L['font-size']) ?? 16) : px(ls) ?? 0) };
  p.Opacity = L.opacity ? fmt(parseFloat(L.opacity)) : '1';
  const ty = /translateY\(([-\d.]+)px\)/.exec(L.transform || '');
  p.RenderTransform = ty ? { translateY: +ty[1] } : { translateY: 0 };
  const r = px(L['border-radius']);
  if (r != null) p.CornerRadius = fmt(r);
  for (const k of Object.keys(p)) if (p[k] === undefined) delete p[k];
  return p;
}

const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);

// ---------- style sets ----------

// Each state also counts as the states before it (pressed is still hovered).
const STATE_ORDER = ['base', 'checked', 'hover', 'pressed', 'disabled'];
const WPF_TRIGGER = {
  checked: '<Trigger Property="ToggleButton.IsChecked" Value="True">',
  hover: '<Trigger Property="IsMouseOver" Value="True">',
  pressed: '<Trigger Property="IsPressed" Value="True">',
  disabled: '<Trigger Property="IsEnabled" Value="False">',
};
const AV_PSEUDO = { checked: ':checked', hover: ':pointerover', pressed: ':pressed', disabled: ':disabled' };

function wpfValue(prop, v) {
  if (prop === 'RenderTransform') return null;
  if (typeof v === 'object' && 'res' in v) return `{DynamicResource ${v.res}}`;
  if (typeof v === 'object' && 'av' in v) return null;
  return v;
}
function avValue(prop, v) {
  if (prop === 'RenderTransform') return v.translateY ? `translateY(${v.translateY}px)` : 'none';
  if (typeof v === 'object' && 'res' in v) return `{DynamicResource ${v.res}}`;
  if (typeof v === 'object' && 'av' in v) return v.av;
  return v;
}

function wpfSetter(prop, v, indent) {
  if (prop === 'RenderTransform')
    return `${indent}<Setter Property="RenderTransform"><Setter.Value><TranslateTransform Y="${v.translateY}"/></Setter.Value></Setter>`;
  const out = wpfValue(prop, v);
  return out == null ? null : `${indent}<Setter Property="${prop}" Value="${out}"/>`;
}

/**
 * Builds the styles for one control family.
 * def: { name, wpfType, avType, axes, states, path(classes, state) -> css path,
 *        wpfTemplate, avTemplate, wpfExtra, avExtra, constant }
 */
export function styleSet(def) {
  const combos = product(def.axes).map((c) => [def.name, ...c]);
  const states = STATE_ORDER.filter((s) => s === 'base' || def.states.includes(s));
  const desired = new Map();
  const want = (combo, state) => {
    const k = combo.join(' ') + '|' + state;
    if (!desired.has(k)) desired.set(k, def.props(combo, state));
    return desired.get(k);
  };
  const props = new Set();
  for (const c of combos) for (const s of states) Object.keys(want(c, s)).forEach((p) => props.add(p));

  // ----- Avalonia: one selector per combination and state, setters only
  // where the cascade so far would give a different value.
  const av = [];
  const avStyles = [];
  const ordered = combos.slice().sort((a, b) => a.length - b.length);
  for (const c of ordered) {
    for (const s of states) {
      const target = { classes: new Set(c), state: s };
      const current = {};
      for (const st of avStyles) {
        const applies = [...st.classes].every((k) => target.classes.has(k)) && covers(states, s, st.state);
        if (applies) Object.assign(current, st.setters);
      }
      const setters = {};
      for (const [p, v] of Object.entries(want(c, s))) if (!same(current[p], v) && !(current[p] === undefined && isDefault(p, v))) setters[p] = v;
      if (!Object.keys(setters).length) continue;
      avStyles.push({ classes: new Set(c), state: s, setters });
      const sel = `${def.avType}${c.map((k) => '.' + k).join('')}${s === 'base' ? '' : AV_PSEUDO[s]}`;
      av.push(`  <Style Selector="${sel}">`);
      for (const [p, v] of Object.entries(setters)) av.push(`    <Setter Property="${p}" Value="${avValue(p, v)}"/>`);
      av.push('  </Style>');
    }
  }
  av.splice(0, 0, ...def.avBase());

  // ----- WPF: one keyed style per combination, BasedOn the family style.
  const wpf = [];
  const baseKey = styleKey([def.name]);
  const baseTriggers = {};
  for (const c of combos) {
    const isBase = c.length === 1;
    const key = styleKey(c);
    const baseVals = want([def.name], 'base');
    const mine = want(c, 'base');
    wpf.push(`  <Style x:Key="${key}" TargetType="${def.wpfType(c)}"${isBase ? '' : ` BasedOn="{StaticResource ${baseKey}}"`}>`);
    for (const [p, v] of Object.entries(mine)) {
      if (!isBase && same(baseVals[p], v)) continue;
      if (isBase && isDefault(p, v)) continue;
      const line = wpfSetter(p, v, '    ');
      if (line) wpf.push(line);
    }
    if (isBase) wpf.push(...def.wpfBase('    '));
    const triggers = [];
    for (const s of states.slice(1)) {
      // What this element would show in state s without its own trigger.
      const current = { ...mine };
      if (!isBase) for (const st of states.slice(1)) if (covers(states, s, st)) Object.assign(current, baseTriggers[st] || {});
      for (const st of states.slice(1, states.indexOf(s))) if (covers(states, s, st)) Object.assign(current, ownTriggers(triggers, st));
      const setters = {};
      for (const [p, v] of Object.entries(want(c, s))) if (!same(current[p], v)) setters[p] = v;
      if (isBase) baseTriggers[s] = setters;
      triggers.push({ state: s, setters });
    }
    const lines = [];
    for (const t of triggers) {
      const body = Object.entries(t.setters).map(([p, v]) => wpfSetter(p, v, '        ')).filter(Boolean);
      if (!body.length) continue;
      lines.push(`      ${WPF_TRIGGER[t.state]}`, ...body, '      </Trigger>');
    }
    if (lines.length) wpf.push('    <Style.Triggers>', ...lines, '    </Style.Triggers>');
    wpf.push('  </Style>');
  }
  return { wpf: wpf.join('\n'), avalonia: av.join('\n'), keys: combos.map(styleKey) };
}

const ownTriggers = (triggers, state) => triggers.find((t) => t.state === state)?.setters || {};

// Does an element in state `target` match a style for state `style`?
function covers(states, target, style) {
  if (style === 'base' || style === target) return true;
  if (target === 'disabled') return false;
  if (style === 'checked') return false; // checked is its own axis of the element, not implied
  return states.indexOf(style) < states.indexOf(target) && style !== 'checked';
}

// Only values every theme already gives. Padding and borders are not among
// them: Fluent and the WPF default theme pad and frame a Button.
const DEFAULTS = { Opacity: '1', RenderTransform: { translateY: 0 } };
const isDefault = (p, v) => p in DEFAULTS && same(DEFAULTS[p], v);

// ---------- families ----------

const FOCUS_WPF = (indent) => [
  `${indent}<Setter Property="FocusVisualStyle">`,
  `${indent}  <Setter.Value>`,
  `${indent}    <Style>`,
  `${indent}      <Setter Property="Control.Template">`,
  `${indent}        <Setter.Value>`,
  `${indent}          <ControlTemplate>`,
  `${indent}            <Rectangle Margin="-4" Stroke="{DynamicResource Vs.Brush.Focus}" StrokeThickness="2" SnapsToDevicePixels="True"/>`,
  `${indent}          </ControlTemplate>`,
  `${indent}        </Setter.Value>`,
  `${indent}      </Setter>`,
  `${indent}    </Style>`,
  `${indent}  </Setter.Value>`,
  `${indent}</Setter>`,
];
// A 16 px glyph drawn inside a control template, so the control needs no icon
// dictionary: a Path in pixels, to centre in a 16 px square.
function glyph16(name, group = 'interface') {
  const svg = readFileSync(new URL(`../../icons/glyphs/current/${group}/${name}-16.svg`, import.meta.url), 'utf8');
  const segs = [...svg.matchAll(/ d="([^"]*)"/g)].flatMap(([, d]) => absolutize(d));
  return `Data="${toXamlPath(transformSegs(segs, { a: 16 / 24, d: 16 / 24 }))}" StrokeThickness="1.33"`;
}
// The ring sits outside the control, and Avalonia clips it with the control.
const FOCUS_AV = (indent) => [
  `${indent}<Setter Property="ClipToBounds" Value="False"/>`,
  `${indent}<Setter Property="FocusAdorner">`,
  `${indent}  <FocusAdornerTemplate>`,
  `${indent}    <Border Margin="-4" BorderThickness="2" BorderBrush="{DynamicResource Vs.Brush.Focus}"/>`,
  `${indent}  </FocusAdornerTemplate>`,
  `${indent}</Setter>`,
];

// A bordered box around its content: buttons, toggle buttons, tabs.
function boxTemplateWpf(indent, radius, targetType) {
  return [
    `${indent}<Setter Property="Template">`,
    `${indent}  <Setter.Value>`,
    `${indent}    <ControlTemplate TargetType="${targetType}">`,
    `${indent}      <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding vs:Vs.CornerRadius}" Padding="{TemplateBinding Padding}" SnapsToDevicePixels="True">`,
    `${indent}        <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}" RecognizesAccessKey="True"/>`,
    `${indent}      </Border>`,
    `${indent}    </ControlTemplate>`,
    `${indent}  </Setter.Value>`,
    `${indent}</Setter>`,
  ];
}
// The same box for a button: a label in capitals and an icon before it, vs:Icon.Lead="plus".
function labelTemplateWpf(indent, radius, targetType) {
  const box = boxTemplateWpf(indent, radius, targetType);
  const at = box.findIndex((l) => l.includes('<ContentPresenter'));
  box.splice(at, 1,
    `${indent}        <DockPanel HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}">`,
    `${indent}          <vs:Icon x:Name="Lead" DockPanel.Dock="Left" Kind="{TemplateBinding vs:Icon.Lead}" Foreground="{TemplateBinding Foreground}" Margin="0,0,8,0"/>`,
    `${indent}          <ContentPresenter VerticalAlignment="{TemplateBinding VerticalContentAlignment}" RecognizesAccessKey="True">`,
    `${indent}            <ContentPresenter.Resources><DataTemplate xmlns:sys="clr-namespace:System;assembly=System.Runtime" DataType="{x:Type sys:String}"><AccessText Text="{Binding Converter={x:Static vs:KitConverter.Capitals}}"/></DataTemplate></ContentPresenter.Resources>`,
    `${indent}          </ContentPresenter>`,
    `${indent}        </DockPanel>`);
  box.splice(box.findIndex((l) => l.includes('</ControlTemplate>')), 0,
    `${indent}      <ControlTemplate.Triggers>`,
    `${indent}        <Trigger Property="vs:Icon.Lead" Value="{x:Null}"><Setter TargetName="Lead" Property="Visibility" Value="Collapsed"/></Trigger>`,
    `${indent}        <Trigger Property="HasContent" Value="False"><Setter TargetName="Lead" Property="Margin" Value="0"/></Trigger>`,
    `${indent}      </ControlTemplate.Triggers>`);
  return box;
}
// The theme that all buttons share: the ring and the box.
export const BOX_THEME = () => [
  '    <ControlTheme x:Key="Vs.Box" TargetType="Button">',
  '      <Setter Property="HorizontalContentAlignment" Value="Center"/>',
  '      <Setter Property="VerticalContentAlignment" Value="Center"/>',
  '      <Setter Property="Cursor" Value="Hand"/>',
  ...FOCUS_AV('      '),
  ...boxTemplateAv('      '),
  '    </ControlTheme>',
].join('\n') + '\n';

function boxTemplateAv(indent) {
  return [
    `${indent}<Setter Property="Template">`,
    `${indent}  <ControlTemplate>`,
    `${indent}    <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding CornerRadius}" Padding="{TemplateBinding Padding}">`,
    `${indent}      <ContentPresenter Content="{TemplateBinding Content}" ContentTemplate="{TemplateBinding ContentTemplate}" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}"/>`,
    `${indent}    </Border>`,
    `${indent}  </ControlTemplate>`,
    `${indent}</Setter>`,
  ];
}

// A box with a label in capitals and an icon before it: vs:Icon.Lead="plus".
function labelTemplateAv(indent) {
  const box = boxTemplateAv(indent);
  const at = box.findIndex((l) => l.includes('<ContentPresenter'));
  box.splice(at, 1,
    `${indent}      <DockPanel HorizontalSpacing="8" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}">`,
    `${indent}        <vs:Icon Kind="{TemplateBinding vs:Icon.Lead}" VerticalAlignment="Center" IsVisible="{TemplateBinding vs:Icon.Lead, Converter={x:Static StringConverters.IsNotNullOrEmpty}}"/>`,
    `${indent}        <ContentPresenter Name="PART_ContentPresenter" Content="{TemplateBinding Content, Converter={x:Static vs:Capitals.Converter}}" ContentTemplate="{TemplateBinding ContentTemplate}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}" RecognizesAccessKey="True" IsVisible="{TemplateBinding Content, Converter={x:Static ObjectConverters.IsNotNull}}"/>`,
    `${indent}      </DockPanel>`);
  return box;
}

const button = {
  name: 'btn',
  wpfRadius: true,
  axes: [['p', 'g', 'd', 'ink', 'ol', 'dq'], ['sm', 'lg'], ['ic']],
  states: ['checked', 'hover', 'pressed', 'disabled'],
  wpfType: () => 'ButtonBase',
  avType: 'Button',
  props(combo, state) {
    const cls = combo.slice();
    if (state === 'checked') cls.push('on');
    const p = boxProps([{ tag: 'button', cls }], state === 'checked' || state === 'base' ? null : state, combo.join('.'));
    delete p.CornerRadius;
    return p;
  },
  wpfBase: (i) => [
    `${i}<Setter Property="HorizontalContentAlignment" Value="Center"/>`,
    `${i}<Setter Property="VerticalContentAlignment" Value="Center"/>`,
    `${i}<Setter Property="Cursor" Value="Hand"/>`,
    `${i}<Setter Property="SnapsToDevicePixels" Value="True"/>`,
    `${i}<Setter Property="vs:Vs.CornerRadius" Value="${fmt(px(computed([{ tag: 'button', cls: ['btn'] }])['border-radius']) ?? 0)}"/>`,
    ...FOCUS_WPF(i),
    ...labelTemplateWpf(i, fmt(px(computed([{ tag: 'button', cls: ['btn'] }])['border-radius']) ?? 0), 'ButtonBase'),
  ],
  avBase() {
    return [
      `  <Style Selector=":is(Button).btn">`,
      `    <Setter Property="CornerRadius" Value="${fmt(px(computed([{ tag: 'button', cls: ['btn'] }])['border-radius']) ?? 0)}"/>`,
      ...labelTemplateAv('    '),
      `  </Style>`,
    ];
  },
};
button.avType = ':is(Button)';

export const FAMILIES = [button];

// Buttons the markup styles with its own classes (tabs, icon buttons, the
// segments of a toggle) get a family of their own, read from the CSS in
// the context where the snippet uses them. Registered while converting.
const extra = new Map();
export const extraFamilies = () => [...extra.values()];
export const resetFamilies = () => extra.clear();

const CHECKED_ATTRS = { 'aria-selected': 'true', 'aria-pressed': 'true', 'aria-checked': 'true' };
const UNCHECKED_ATTRS = { 'aria-selected': 'false', 'aria-pressed': 'false', 'aria-checked': 'false' };

function familyFor(n, path) {
  const cls = classes(n).filter((k) => k !== 'on' && k !== 'dis');
  const parent = path.at(-2);
  const where = parent?.cls?.length ? parent.cls.join('-') : parent?.tag || 'x';
  const classed = cls.length ? cls.join('-') : `${where}-${n.attrs.role || n.tag}`;
  // A button that only looks like a control with a style of its own (a select
  // in a filter bar) can't share that control's key.
  const base0 = ['cbx', 'rdo', 'swi', 'iw', 'sel', 'sld'].includes(classed) ? `${classed}-button` : classed;
  const context = path.slice(0, -1).map(({ tag, cls: c, attrs }) => ({ tag, cls: c, attrs }));
  const self = (checked) => ({ tag: n.tag, cls: checked ? [...cls, 'on'] : cls, attrs: { ...n.attrs, ...(checked ? CHECKED_ATTRS : UNCHECKED_ATTRS) } });
  const base = computed([...PAGE_PATH_EARLY, ...context, self(false)]);
  const radius = fmt(px(base['border-radius']) ?? 0);
  const cache = new Map();
  const raw = (state) => {
    if (!cache.has(state)) cache.set(state, boxProps([...PAGE_PATH_EARLY, ...context, self(state === 'checked')], state === 'checked' || state === 'base' ? null : state, base0));
    return { ...cache.get(state) };
  };
  // The same classes can look different in another context (a copy button
  // in a command line has a divider): those get the context in their name.
  const look = JSON.stringify(['base', 'checked', 'hover'].map(raw));
  let name = base0;
  for (let i = 2; extra.has(name) && extra.get(name).look !== look; i++) name = i === 2 ? `${base0}-${where}` : `${base0}-${where}${i}`;
  if (extra.has(name)) return extra.get(name);
  const def = {
    name,
    look,
    axes: [],
    states: ['checked', 'hover', 'pressed', 'disabled'],
    wpfType: () => 'ButtonBase',
    avType: ':is(Button)',
    props(combo, state) {
      const p = raw(state);
      delete p.CornerRadius;
      if (!p.Background) p.Background = 'Transparent';
      // An edge drawn only in some states (a selected tab's underline) keeps
      // its room in the others, so the label doesn't move.
      const edge = ['base', ...def.states].map((st) => raw(st).BorderThickness).find((t) => t && t !== '0');
      if (edge && (!p.BorderThickness || p.BorderThickness === '0')) {
        const lit = ['base', ...def.states].map(raw).find((q) => q.BorderThickness === edge);
        Object.assign(p, { BorderThickness: edge, BorderBrush: 'Transparent', Padding: lit.Padding });
      }
      return p;
    },
    wpfBase: (i) => [
      `${i}<Setter Property="HorizontalContentAlignment" Value="${align(base)}"/>`,
      `${i}<Setter Property="VerticalContentAlignment" Value="Center"/>`,
      `${i}<Setter Property="Cursor" Value="Hand"/>`,
      `${i}<Setter Property="vs:Vs.CornerRadius" Value="${radius}"/>`,
      ...FOCUS_WPF(i),
      ...boxTemplateWpf(i, radius, 'ButtonBase'),
    ],
    avBase: () => [
      `  <Style Selector=":is(Button).${name}">`,
      '    <Setter Property="Theme" Value="{StaticResource Vs.Box}"/>',
      ...(align(base) === 'Center' ? [] : [`    <Setter Property="HorizontalContentAlignment" Value="${align(base)}"/>`]),
      `    <Setter Property="CornerRadius" Value="${radius}"/>`,
      `  </Style>`,
    ],
  };
  extra.set(name, def);
  return def;
}

const align = (cs) => (/space-between/.test(cs['justify-content'] || '') ? 'Stretch' : /start|left/.test(cs['justify-content'] || '') || (cs.display === 'flex' && !cs['justify-content']) ? 'Left' : /end|right/.test(cs['justify-content'] || '') ? 'Right' : 'Center');

// ---------- snippet markup -> controls ----------

const BUTTON_AXES = new Set(button.axes.flat());

function buttonNode(n, path, conv) {
  const cls = classes(n);
  const isBtn = cls.includes('btn') && cls.every((k) => k === 'btn' || k === 'on' || k === 'dis' || BUTTON_AXES.has(k));
  const checked = cls.includes('on') || ['aria-pressed', 'aria-selected', 'aria-checked'].some((a) => n.attrs[a] === 'true');
  const toggles = ['aria-pressed', 'aria-selected', 'aria-checked'].some((a) => a in n.attrs) || cls.includes('on');
  const style = isBtn ? ['btn', ...button.axes.flatMap((axis) => axis.filter((v) => cls.includes(v)))] : [familyFor(n, path).name];
  const cs = computed([{ tag: 'html' }, { tag: 'body' }, ...path]);
  // The content is laid out like any other box: text, icons, a spacer.
  const items = conv.items(n, path, styleOf(path), {});
  const radio = ['tab', 'radio'].includes(n.attrs.role);
  const node = { t: radio ? 'RadioButton' : toggles ? 'ToggleButton' : 'Button', a: {}, style, c: [] };
  if (checked) node.a.IsChecked = 'True';
  // Where the markup's context changes the button (a button group squares
  // inner corners and overlaps borders), say so on the button itself.
  const alone = isBtn ? computed([{ tag: 'html' }, { tag: 'body' }, { tag: n.tag, cls }]) : computed([{ tag: 'html' }, { tag: 'body' }, ...path.slice(0, -1), { tag: n.tag, cls, attrs: n.attrs }]);
  const r = (v) => (v || '0').split(/\s+/).map((x) => fmt(px(x) ?? 0));
  if (cs['border-radius'] !== alone['border-radius']) {
    const [tl, tr = tl, br = tl, bl = tr] = r(cs['border-radius']);
    node.a.CornerRadius = { av: [tl, tr, br, bl].join(','), wpf: null };
    node.a['vs:Vs.CornerRadius'] = { wpf: [tl, tr, br, bl].join(','), av: null };
  }
  if (!isBtn && sides(cs, 'border') !== sides(alone, 'border')) node.a.BorderThickness = sides(cs, 'border');
  const ml = px(cs['margin-left']), mt = px(cs['margin-top']);
  if (ml || mt) node.a.Margin = `${fmt(ml ?? 0)},${fmt(mt ?? 0)},0,0`;
  if (n.attrs.disabled != null || n.attrs['aria-disabled'] === 'true' || cls.includes('dis')) node.a.IsEnabled = 'False';
  if (n.attrs['aria-label'] && !items.some((k) => k.text)) node.a['AutomationProperties.Name'] = n.attrs['aria-label'];
  const only = items.length === 1 ? items[0] : null;
  if (only?.text && only.runs.length === 1 && !Object.keys(only.runs[0].a).length) node.content = only.runs[0].text;
  else if (only) node.c = [only.node ?? { t: 'TextBlock', a: {}, runs: only.runs }];
  else if (items.length) node.c = [conv.panel(styleOf(path), items)];
  // Content that spreads across the button (a label and a chevron pushed to the end) fills it.
  if (node.c[0]?.t === 'Grid' && node.c[0].tracks?.cols?.includes('*')) node.a.HorizontalContentAlignment = 'Stretch';
  if (items.some((it) => it.node?.placed || it.node?.pending)) throw new WebOnly('places boxes inside a button');
  // A button that opens the part after it (aria-expanded), where the page
  // script toggles its parent open: vs:Disclosure does the same.
  if ('aria-expanded' in n.attrs && JS_STATES.some(([k]) => path.at(-2)?.cls?.includes(k))) node.a['vs:Disclosure.IsOpen'] = n.attrs['aria-expanded'] === 'true' ? 'True' : 'False';
  // A copy button copies its code block, as js/vaporsoft.js does on the web.
  const copies = cls.some((k) => ['copy', 'cw-btn', 'dc-copy', 'mk-copy'].includes(k)) && (!cls.includes('cw-btn') || /copy/i.test(n.attrs['aria-label'] || textOf(n)));
  const block = copies && [...path].reverse().find((e) => e.node && (e.cls || []).some((k) => ['cw', 'dc-code', 'cmd', 'ex'].includes(k)));
  if (block) {
    const code = (function find(x) { for (const c of elements(x)) { if (c.tag === 'pre' || c.tag === 'code') return c; const hit = find(c); if (hit) return hit; } return null; })(block.node);
    // One line per .l line; the prompt ($) is never copied.
    const text = (x) => (x.tag === '#text' ? x.text : classes(x).includes('p') && block.cls.includes('cmd') ? '' : (x.children || []).map(text).join('') + (classes(x).includes('l') ? '\n' : ''));
    const txt = code ? text(code).trim() : '';
    if (txt) node.a['vs:Copy.Text'] = txt;
  }
  // A block-level button (a select's face) fills its line, as on the web.
  if ((!/^inline/.test(cs.display || 'inline') && px(cs.width) == null) || cs.width === '100%') node.a.HorizontalAlignment = 'Stretch';
  conv.uses.add(styleKey(style));
  return node;
}

// A tag field: its chips are an ItemsControl of strings drawn with the first
// chip as the template, so vs:Tags (Behaviours.cs) can add one on Enter or a
// comma and remove one with its button or Backspace, as the page script does.
function tagList(n, path, conv, field, before) {
  const chips = before.filter((c) => c.tag !== '#text');
  if (!chips.length || chips.some((c) => !classes(c).includes('chip'))) throw new WebOnly('a tag field holds something other than chips');
  const entry = { tag: n.tag, cls: classes(n), attrs: n.attrs };
  const chip = conv.node(chips[0], [...path.slice(0, -1), entry], {}, false, { index: 0, count: chips.length });
  const label = textOf(chips[0]).trim();
  // The chip's own label becomes the item; its remove button is named for it.
  const bind = (x) => {
    if (x.t === 'TextBlock' && (x.a.Text === label || x.runs?.[0]?.text === label)) { delete x.runs; x.a.Text = { raw: '{Binding}' }; }
    if (/Button$/.test(x.t)) x.a['AutomationProperties.Name'] = 'Remove tag';
    (x.c || []).forEach(bind);
  };
  bind(chip);
  for (const k of ['HorizontalAlignment']) delete chip.a[k];
  chip.a.VerticalAlignment = 'Center';
  const gap = fmt(px(computed([...PAGE_PATH, ...path]).gap) ?? 8);
  chip.a.Margin = { wpf: `0,0,${gap},0`, av: null };
  const panel = { t: 'StackPanel', a: { Orientation: 'Horizontal' }, gap: { Horizontal: +gap }, c: [] };
  const slots = { 'ItemsControl.ItemsPanel': { t: 'ItemsPanelTemplate', a: {}, c: [panel] }, 'ItemsControl.ItemTemplate': { t: 'DataTemplate', a: { 'x:DataType': { av: 'x:String', wpf: null } }, c: [chip] } };
  const list = { t: 'ItemsControl', a: { Margin: '12,0,0,0', VerticalAlignment: 'Center' }, slots: { avalonia: slots, wpf: slots }, c: chips.map((c) => ({ t: 'String', ns: { avalonia: 'x', wpf: 'sys' }, text: textOf(c).trim(), a: {} })) };
  field.slots ??= { avalonia: {}, wpf: {} };
  field.slots.avalonia['TextBox.InnerLeftContent'] = list;
  field.slots.wpf['vs:Vs.Leading'] = list;
  field.a['vs:Tags.Input'] = 'True';
}

/** Map a snippet element to a control node. With conv = null, only tests. */
export function matchControl(n, path, conv) {
  const cls = classes(n);
  if (cls.includes('sld') && n.attrs.role === 'slider') return conv ? sliderNode(n, path, conv) : true;
  if (n.tag === 'button' && cls.includes('sel') && n.attrs['aria-haspopup'] === 'listbox') {
    const node = conv ? selectNode(n, path, conv) : true;
    if (node) return node;
  }
  if ((n.tag === 'button' || n.tag === 'a') && cls.includes('btn')) {
    if (!conv) return true;
    return buttonNode(n, path, conv);
  }
  if (n.tag === 'button' || ((n.tag === 'a' || n.tag === 'div' || n.tag === 'span') && ['button', 'tab'].includes(n.attrs.role))) {
    return conv ? buttonNode(n, path, conv) : true;
  }
  if (cls.includes('ch') && elements(n).some((c) => ['cbx', 'rdo', 'swi'].some((k) => classes(c).includes(k)))) {
    return conv ? choiceNode(n, path, conv) : true;
  }
  if (['cbx', 'rdo', 'swi'].some((k) => cls.includes(k)) && ['switch', 'checkbox', 'radio'].includes(n.attrs.role)) {
    return conv ? choiceNode(n, path, conv) : true;
  }
  if (cls.includes('iw') && !cls.includes('sel') && elements(n).some((c) => c.tag === 'input' || c.tag === 'textarea')) {
    return conv ? fieldNode(n, path, conv) : true;
  }
  return conv ? null : false;
}

// ---------- hand-drawn control templates, values from the CSS ----------

const PAGE_PATH = [{ tag: 'html' }, { tag: 'body' }];
const both = (path, state) => ({ L: computed([...PAGE_PATH, ...path], { theme: 'light', state }), D: computed([...PAGE_PATH, ...path], { theme: 'dark', state }) });
const brushOf = ({ L, D }, prop, name, darkProp = prop) => {
  const k = brushKey(L[prop], D[darkProp], name);
  return k ? `{DynamicResource ${k}}` : 'Transparent';
};
// First colour of a box-shadow ring, for the switch track.
const ringColor = (v) => /(#[0-9a-f]{3,8}|rgba?\([^)]*\))\s*(?:,|$)/i.exec(v || '')?.[1];
const ringOf = (cs, name) => {
  const k = brushKey(ringColor(cs.L['box-shadow']), ringColor(cs.D['box-shadow']), name);
  return k ? `{DynamicResource ${k}}` : 'Transparent';
};
const textSetters = ({ L }) => {
  const s = [];
  const font = fontKey(L['font-family']);
  if (font) s.push(['FontFamily', `{DynamicResource ${font}}`]);
  if (px(L['font-size']) != null) s.push(['FontSize', fmt(px(L['font-size']))]);
  if (fontWeight(L['font-weight'])) s.push(['FontWeight', fontWeight(L['font-weight'])]);
  return s;
};
const setterLines = (list, i) => list.map(([p, v]) => `${i}<Setter Property="${p}" Value="${v}"/>`);

/** Checkbox, radio and switch: the .ch row with its .cbx, .rdo or .swi box. */
function choiceStyles() {
  const row = both([{ tag: 'span', cls: ['ch'] }]);
  const gap = fmt(px(row.L.gap) ?? 8);
  const dis = fmt(parseFloat(both([{ tag: 'span', cls: ['ch', 'dis'] }]).L.opacity || '1'));
  // The row is as tall as one line of its label.
  const line = fmt((parseFloat(row.L['line-height']) || 1.2) * (px(row.L['font-size']) ?? 14));
  const rowSetters = [['Foreground', brushOf(row, 'color', 'ch.Text')], ...textSetters(row), ['MinHeight', line], ['Cursor', 'Hand'], ['Background', 'Transparent']];
  const wpf = [], av = [];

  // A control with no label is only its box: no gap beside it.
  const labelWpf = `<ContentPresenter x:Name="Label" Grid.Column="1" Margin="${gap},0,0,0" VerticalAlignment="Center" RecognizesAccessKey="True"/>`;
  const labelAv = `<ContentPresenter Name="PART_ContentPresenter" Grid.Column="1" Margin="${gap},0,0,0" VerticalAlignment="Center" Content="{TemplateBinding Content}" ContentTemplate="{TemplateBinding ContentTemplate}" IsVisible="{TemplateBinding Content, Converter={x:Static ObjectConverters.IsNotNull}}"/>`;
  const noLabelWpf = '            <Trigger Property="HasContent" Value="False"><Setter TargetName="Label" Property="Visibility" Value="Collapsed"/></Trigger>';
  // The keyboard focus ring goes around the box, 2 px outside it, not around the row.
  const focusWpf = (w, h) => FOCUS_WPF('    ').map((l) => l.replace('<Rectangle Margin="-4"', `<Rectangle Width="${+w + 8}" Height="${+h + 8}" Margin="-4,0,0,0" HorizontalAlignment="Left" VerticalAlignment="Center"`));
  const focusAv = (w, h) => FOCUS_AV('    ').map((l) => l.replace('<Border Margin="-4"', `<Border Width="${+w + 8}" Height="${+h + 8}" Margin="-4,-4,0,-4" HorizontalAlignment="Left" VerticalAlignment="Center"`));

  const box = (kind, wpfType) => {
    const off = both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls: [kind] }]);
    const on = both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls: [kind, 'on'] }]);
    const hover = both([{ tag: 'span', cls: ['ch', 'is-hover'] }, { tag: 'span', cls: [kind] }]);
    const w = fmt(px(off.L.width)), h = fmt(px(off.L.height)), bw = fmt(px(off.L['border-top-width']) ?? 0);
    const round = off.L['border-radius'] === '50%';
    const r = round ? null : fmt(px(off.L['border-radius']) ?? 0);
    const offBg = brushOf(off, 'background-color', `${kind}.Background`), offBd = brushOf(off, 'border-top-color', `${kind}.Border`);
    const onBg = brushOf(on, 'background-color', `${kind}.On.Background`), onBd = brushOf(on, 'border-top-color', `${kind}.On.Border`);
    const hoverBd = brushOf(hover, 'border-top-color', `${kind}.Hover.Border`);
    // The mark: a radio's dot (its ::after), or a checkbox's check and, for
    // the third state, its bar.
    const marks = [];
    if (round) {
      const d = both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls: ['rdo', 'on'] }, { tag: 'span', cls: ['rdo', 'on'], el: 'after' }]);
      const size = fmt(px(d.L.width) ?? 8);
      marks.push(['Dot', `<Ellipse NAME Width="${size}" Height="${size}" Fill="${brushOf(d, 'background-color', 'rdo.Dot')}" HIDDEN/>`]);
    } else {
      const m = both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls: ['cbx', 'mid'] }, { tag: 'span', cls: ['cbx', 'mid'], el: 'after' }]);
      marks.push(['Check', `<Path NAME Width="16" Height="16" ${glyph16('check')} Stroke="${brushOf(on, 'color', 'cbx.On.Mark')}" CAPS HIDDEN/>`]);
      marks.push(['Bar', `<Rectangle NAME Width="${fmt(px(m.L.width) ?? 8)}" Height="${fmt(px(m.L.height) ?? 2)}" Fill="${brushOf(m, 'background-color', 'cbx.Mid.Mark')}" HIDDEN/>`]);
    }
    const face = round
      ? `<Ellipse NAME Fill="${offBg}" Stroke="${offBd}" StrokeThickness="${bw}"/>`
      : `<Border NAME CornerRadius="${r}" BorderThickness="${bw}" Background="${offBg}" BorderBrush="${offBd}"/>`;
    const shape = (named, hidden, caps) =>
      `<Grid Width="${w}" Height="${h}" VerticalAlignment="Center">${[['Box', face], ...marks].map(([n, xml]) => xml.replace('NAME', named(n)).replace('HIDDEN', hidden).replace('CAPS', caps)).join('')}</Grid>`;
    const name = kind;
    const boxEl = round ? 'Ellipse' : 'Border';
    const fill = round ? 'Fill' : 'Background', stroke = round ? 'Stroke' : 'BorderBrush';
    const filled = (target) => `<Setter TargetName="Box" Property="${fill}" Value="${onBg}"/><Setter TargetName="Box" Property="${stroke}" Value="${onBd}"/><Setter TargetName="${target}" Property="Visibility" Value="Visible"/>`;
    // WPF
    wpf.push(`  <Style x:Key="Vs.${name}" TargetType="${wpfType}">`, ...setterLines(rowSetters, '    '), ...focusWpf(w, h), '    <Setter Property="Template">', '      <Setter.Value>', `        <ControlTemplate TargetType="${wpfType}">`,
      '          <Grid Background="{TemplateBinding Background}">',
      '            <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition/></Grid.ColumnDefinitions>',
      `            ${shape((n) => `x:Name="${n}"`, 'Visibility="Collapsed"', 'StrokeStartLineCap="Square" StrokeEndLineCap="Square"')}`,
      `            ${labelWpf}`,
      '          </Grid>', '          <ControlTemplate.Triggers>', noLabelWpf,
      `            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Box" Property="${stroke}" Value="${hoverBd}"/></Trigger>`,
      `            <Trigger Property="IsChecked" Value="True">${filled(marks[0][0])}</Trigger>`,
      ...(marks[1] ? [`            <Trigger Property="IsChecked" Value="{x:Null}">${filled(marks[1][0])}</Trigger>`] : []),
      `            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="${dis}"/></Trigger>`,
      '          </ControlTemplate.Triggers>', '        </ControlTemplate>', '      </Setter.Value>', '    </Setter>', '  </Style>');
    // Avalonia
    const sel = `${wpfType}.${name}`;
    const states = marks.map(([mark], i) => [i ? ':indeterminate' : ':checked', mark]);
    av.push(`  <Style Selector="${sel}">`, ...setterLines(rowSetters, '    '), ...focusAv(w, h), '    <Setter Property="Template">', '      <ControlTemplate>',
      '        <Grid ColumnDefinitions="Auto,*" Background="{TemplateBinding Background}">',
      `          ${shape((n) => `Name="${n}"`, 'IsVisible="False"', 'StrokeLineCap="Square"')}`,
      `          ${labelAv}`,
      '        </Grid>', '      </ControlTemplate>', '    </Setter>', '  </Style>',
      `  <Style Selector="${sel}:pointerover /template/ ${boxEl}#Box"><Setter Property="${stroke}" Value="${hoverBd}"/></Style>`,
      ...states.flatMap(([state, mark]) => [
        `  <Style Selector="${sel}${state} /template/ ${boxEl}#Box"><Setter Property="${fill}" Value="${onBg}"/><Setter Property="${stroke}" Value="${onBd}"/></Style>`,
        `  <Style Selector="${sel}${state} /template/ ${/^<(\w+)/.exec(marks.find(([m]) => m === mark)[1])[1]}#${mark}"><Setter Property="IsVisible" Value="True"/></Style>`]),
      `  <Style Selector="${sel}:disabled"><Setter Property="Opacity" Value="${dis}"/></Style>`);
  };
  box('cbx', 'CheckBox');
  box('rdo', 'RadioButton');

  // The switch: a framed track, half knob and half fill; the fill moves
  // to the knob's other side when it is on.
  const off = both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls: ['swi'] }]);
  const on = both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls: ['swi', 'on'] }]);
  const w = fmt(px(off.L.width)), h = fmt(px(off.L.height)), r = fmt(px(off.L['border-radius']) ?? 0);
  const frame = /inset 0 0 0 ([\d.]+)px/.exec(off.L['box-shadow'] || '')?.[1] || '2';
  // The knob is the ::after; it can change colour when on (white in dark).
  const knobOf = (cls, name) => brushOf(both([{ tag: 'span', cls: ['ch'] }, { tag: 'span', cls }, { tag: 'span', cls, el: 'after' }]), 'background-color', name);
  const knob = knobOf(['swi'], 'swi.Knob'), onKnob = knobOf(['swi', 'on'], 'swi.On.Knob');
  const offC = ringOf(off, 'swi.Track'), onC = ringOf(on, 'swi.On.Track');
  const hoverC = ringOf(both([{ tag: 'span', cls: ['ch', 'is-hover'] }, { tag: 'span', cls: ['swi'] }]), 'swi.Hover.Track');
  const hoverOnC = ringOf(both([{ tag: 'span', cls: ['ch', 'is-hover'] }, { tag: 'span', cls: ['swi', 'on'] }]), 'swi.On.Hover.Track');
  const track = (named, hide) =>
    `<Border ${named('Track')} Width="${w}" Height="${h}" CornerRadius="${r}" BorderThickness="${frame}" BorderBrush="${offC}" Background="${knob}" VerticalAlignment="Center"><Grid ${hide}><Border ${named('Fill')} Grid.Column="1" Background="${offC}"/></Grid></Border>`;
  const paint = (edge, knobC) => `<Setter TargetName="Track" Property="BorderBrush" Value="${edge}"/><Setter TargetName="Fill" Property="Background" Value="${edge}"/>${knobC ? `<Setter TargetName="Track" Property="Background" Value="${knobC}"/>` : ''}`;
  wpf.push('  <Style x:Key="Vs.swi" TargetType="CheckBox">', ...setterLines(rowSetters, '    '), ...focusWpf(w, h), '    <Setter Property="Template">', '      <Setter.Value>', '        <ControlTemplate TargetType="CheckBox">',
    '          <Grid Background="{TemplateBinding Background}">',
    '            <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition/></Grid.ColumnDefinitions>',
    `            ${track((n) => `x:Name="${n}"`, '').replace('<Grid >', '<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions>')}`,
    `            ${labelWpf}`,
    '          </Grid>', '          <ControlTemplate.Triggers>', noLabelWpf,
    `            <Trigger Property="IsMouseOver" Value="True">${paint(hoverC)}</Trigger>`,
    `            <Trigger Property="IsChecked" Value="True"><Setter TargetName="Fill" Property="Grid.Column" Value="0"/>${paint(onC, onKnob)}</Trigger>`,
    `            <MultiTrigger><MultiTrigger.Conditions><Condition Property="IsChecked" Value="True"/><Condition Property="IsMouseOver" Value="True"/></MultiTrigger.Conditions>${paint(hoverOnC)}</MultiTrigger>`,
    `            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="${dis}"/></Trigger>`,
    '          </ControlTemplate.Triggers>', '        </ControlTemplate>', '      </Setter.Value>', '    </Setter>', '  </Style>');
  const paintAv = (state, edge, knobC = '') => [
    `  <Style Selector="CheckBox.swi${state} /template/ Border#Fill"><Setter Property="Background" Value="${edge}"/></Style>`,
    `  <Style Selector="CheckBox.swi${state} /template/ Border#Track"><Setter Property="BorderBrush" Value="${edge}"/>${knobC && `<Setter Property="Background" Value="${knobC}"/>`}</Style>`];
  av.push('  <Style Selector="CheckBox.swi">', ...setterLines(rowSetters, '    '), ...focusAv(w, h), '    <Setter Property="Template">', '      <ControlTemplate>',
    '        <Grid ColumnDefinitions="Auto,*" Background="{TemplateBinding Background}">',
    `          ${track((n) => `Name="${n}"`, 'ColumnDefinitions="*,*"')}`,
    `          ${labelAv}`,
    '          <!-- ToggleSwitch asks for these two parts. The track above draws the switch. -->',
    '          <Panel Name="PART_SwitchKnob" IsVisible="False"/><Panel Name="PART_MovingKnobs" IsVisible="False"/>',
    '        </Grid>', '      </ControlTemplate>', '    </Setter>', '  </Style>',
    ...paintAv(':pointerover', hoverC), ...paintAv(':checked', onC, onKnob), ...paintAv(':checked:pointerover', hoverOnC),
    '  <Style Selector="CheckBox.swi:checked /template/ Border#Fill"><Setter Property="Grid.Column" Value="0"/></Style>',
    `  <Style Selector="CheckBox.swi:disabled"><Setter Property="Opacity" Value="${dis}"/></Style>`);
  return { wpf: wpf.join('\n'), avalonia: av.join('\n') };
}

/** Text fields: the .iw well around an input or textarea. */
function fieldStyles() {
  const ctx = [{ tag: 'label', cls: ['fld'] }];
  const well = both([...ctx, { tag: 'span', cls: ['iw'] }]);
  const hover = both([...ctx, { tag: 'span', cls: ['iw', 'is-hover'] }]);
  const focus = both([...ctx, { tag: 'span', cls: ['iw', 'is-focus'] }]);
  const input = both([...ctx, { tag: 'span', cls: ['iw'] }, { tag: 'input', attrs: { type: 'text' } }]);
  const area = both([...ctx, { tag: 'span', cls: ['iw'] }, { tag: 'textarea' }]);
  const h = fmt(px(well.L.height) ?? px(well.L['min-height']) ?? 32);
  const r = fmt(px(well.L['border-radius']) ?? 0);
  const bw = fmt(px(well.L['border-top-width']) ?? 1);
  const pad = (cs) => ['left', 'top', 'right', 'bottom'].map((s) => fmt(px(cs.L[`padding-${s}`]) ?? 0)).join(',');
  const setters = (cs) => [
    ['Background', brushOf(well, 'background-color', 'iw.Background')],
    ['BorderBrush', brushOf(well, 'border-top-color', 'iw.Border')],
    ['BorderThickness', bw],
    ['Foreground', brushOf(cs, 'color', 'iw.Text')],
    ['CaretBrush', brushOf(cs, 'color', 'iw.Text')],
    ...textSetters(cs),
    ['Padding', pad(cs)],
  ];
  const hoverBd = brushOf(hover, 'border-top-color', 'iw.Hover.Border'), focusBd = brushOf(focus, 'border-top-color', 'iw.Focus.Border');
  const placeholder = `{DynamicResource ${brushKey('var(--mute)', 'var(--mute)', 'iw.Placeholder')}}`;
  const wpf = [], av = [];
  for (const [key, cs, multi] of [['iw', input, false], ['iw.area', area, true]]) {
    const extra = multi
      ? [['AcceptsReturn', 'True'], ['TextWrapping', 'Wrap'], ['VerticalContentAlignment', 'Top'], ['MinHeight', fmt(px(area.L['min-height']) ?? 96)]]
      : [['Height', h], ['VerticalContentAlignment', 'Center']];
    wpf.push(`  <Style x:Key="Vs.${key}" TargetType="TextBox">`, ...setterLines([...setters(cs), ...extra], '    '),
      `    <Setter Property="vs:Vs.CornerRadius" Value="${r}"/>`,
      '    <Setter Property="Template">', '      <Setter.Value>', '        <ControlTemplate TargetType="TextBox">',
      '          <Border x:Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding vs:Vs.CornerRadius}" SnapsToDevicePixels="True">',
      '            <Grid>', '              <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>',
      '              <ContentPresenter Content="{TemplateBinding vs:Vs.Leading}" VerticalAlignment="Center"/>',
      '              <ScrollViewer x:Name="PART_ContentHost" Grid.Column="1" Margin="-2,0" VerticalAlignment="{TemplateBinding VerticalContentAlignment}" Focusable="False" HorizontalScrollBarVisibility="Hidden" VerticalScrollBarVisibility="Hidden"/>',
      `              <TextBlock x:Name="Placeholder" Grid.Column="1" Margin="{TemplateBinding Padding}" Text="{TemplateBinding vs:Vs.Placeholder}" Foreground="${placeholder}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}" IsHitTestVisible="False" Visibility="Collapsed"/>`,
      '              <ContentPresenter Grid.Column="2" Content="{TemplateBinding vs:Vs.Trailing}" VerticalAlignment="Center"/>',
      '            </Grid>', '          </Border>', '          <ControlTemplate.Triggers>',
      '            <Trigger Property="Text" Value=""><Setter TargetName="Placeholder" Property="Visibility" Value="Visible"/></Trigger>',
      `            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Bd" Property="BorderBrush" Value="${hoverBd}"/></Trigger>`,
      `            <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Bd" Property="BorderBrush" Value="${focusBd}"/></Trigger>`,
      '            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger>',
      '          </ControlTemplate.Triggers>', '        </ControlTemplate>', '      </Setter.Value>', '    </Setter>', '  </Style>');
    const sel = `TextBox.${key.replace('.', '.')}`;
    av.push(`  <Style Selector="${sel}">`, ...setterLines([...setters(cs), ...extra, ['CornerRadius', r], ['PlaceholderForeground', placeholder]], '    '),
      '    <Setter Property="Template">', '      <ControlTemplate>',
      '        <Border Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding CornerRadius}">',
      '          <Grid ColumnDefinitions="Auto,*,Auto">',
      '            <StackPanel Orientation="Horizontal">',
      '              <vs:Icon Kind="{TemplateBinding vs:Icon.Lead}" Margin="12,0,-4,0" VerticalAlignment="Center" Foreground="{DynamicResource Vs.Brush.Mute}" IsVisible="{TemplateBinding vs:Icon.Lead, Converter={x:Static StringConverters.IsNotNullOrEmpty}}"/>',
      '              <ContentPresenter Content="{TemplateBinding InnerLeftContent}" VerticalAlignment="Center"/>',
      '            </StackPanel>',
      '            <ScrollViewer Name="PART_ScrollViewer" Grid.Column="1" Margin="{TemplateBinding Padding}" HorizontalScrollBarVisibility="Hidden" VerticalScrollBarVisibility="Hidden" VerticalAlignment="{TemplateBinding VerticalContentAlignment}">',
      '              <Panel>',
      '                <TextBlock Name="PART_Placeholder" Text="{TemplateBinding PlaceholderText}" Foreground="{TemplateBinding PlaceholderForeground}" IsVisible="{TemplateBinding Text, Converter={x:Static StringConverters.IsNullOrEmpty}}" TextWrapping="{TemplateBinding TextWrapping}"/>',
      '                <TextPresenter Name="PART_TextPresenter" Text="{TemplateBinding Text, Mode=TwoWay}" CaretIndex="{TemplateBinding CaretIndex}" SelectionStart="{TemplateBinding SelectionStart}" SelectionEnd="{TemplateBinding SelectionEnd}" TextAlignment="{TemplateBinding TextAlignment}" TextWrapping="{TemplateBinding TextWrapping}" PasswordChar="{TemplateBinding PasswordChar}" RevealPassword="{TemplateBinding RevealPassword}" SelectionBrush="{TemplateBinding SelectionBrush}" SelectionForegroundBrush="{TemplateBinding SelectionForegroundBrush}" CaretBrush="{TemplateBinding CaretBrush}"/>',
      '              </Panel>', '            </ScrollViewer>',
      '            <ContentPresenter Grid.Column="2" Content="{TemplateBinding InnerRightContent}" VerticalAlignment="Center"/>',
      '          </Grid>', '        </Border>', '      </ControlTemplate>', '    </Setter>', '  </Style>',
      `  <Style Selector="${sel}:pointerover /template/ Border#Bd"><Setter Property="BorderBrush" Value="${hoverBd}"/></Style>`,
      `  <Style Selector="${sel}:focus-within /template/ Border#Bd"><Setter Property="BorderBrush" Value="${focusBd}"/></Style>`,
      `  <Style Selector="${sel}:disabled"><Setter Property="Opacity" Value="0.4"/></Style>`);
  }
  return { wpf: wpf.join('\n'), avalonia: av.join('\n') };
}

/** Select: the .iw.sel face as a ComboBox, its .lb list and .opt rows. */
function selectStyles() {
  const ctx = [{ tag: 'div', cls: ['fld'] }];
  const face = both([...ctx, { tag: 'button', cls: ['iw', 'sel'] }]);
  const hover = both([...ctx, { tag: 'button', cls: ['iw', 'sel', 'is-hover'] }]);
  const focus = both([...ctx, { tag: 'button', cls: ['iw', 'sel', 'is-focus'] }]);
  const chev = both([...ctx, { tag: 'button', cls: ['iw', 'sel'] }, { tag: 'svg', cls: ['i'] }]);
  // The chosen value sits in a span with its own padding and type.
  const value = both([...ctx, { tag: 'button', cls: ['iw', 'sel'] }, { tag: 'span' }]);
  const list = both([...ctx, { tag: 'div', cls: ['lb'], attrs: { role: 'listbox' } }]);
  const opt = (attrs, cls = []) => both([...ctx, { tag: 'div', cls: ['lb'], attrs: { role: 'listbox' } }, { tag: 'div', cls: ['opt', ...cls], attrs: { role: 'option', ...attrs } }]);
  const item = opt({ 'aria-selected': 'false' }), itemHover = opt({ 'aria-selected': 'false' }, ['hi']), itemOn = opt({ 'aria-selected': 'true' });
  const pad = (cs) => ['left', 'top', 'right', 'bottom'].map((sd) => fmt(px(cs.L[`padding-${sd}`]) ?? 0)).join(',');
  const r = fmt(px(face.L['border-radius']) ?? 0), lr = fmt(px(list.L['border-radius']) ?? 0), ir = fmt(px(item.L['border-radius']) ?? 0);
  const h = fmt(px(face.L.height) ?? px(face.L['min-height']) ?? 32);
  const faceSetters = [
    ['Background', brushOf(face, 'background-color', 'sel.Background')],
    ['BorderBrush', brushOf(face, 'border-top-color', 'sel.Border')],
    ['BorderThickness', fmt(px(face.L['border-top-width']) ?? 1)],
    ['Foreground', brushOf(value, 'color', 'sel.Text')],
    ...textSetters(value),
    ['Padding', ['left', 'top', 'right', 'bottom'].map((sd, i) => fmt((px(face.L[`padding-${sd}`]) ?? 0) + (i === 0 ? px(value.L['padding-left']) ?? 0 : 0))).join(',')],
    ['Height', h],
    ['Cursor', 'Hand'],
  ];
  const itemSetters = [['Foreground', brushOf(item, 'color', 'opt.Text')], ...textSetters(item), ['Padding', pad(item)], ['Height', fmt(px(item.L.height) ?? 34)], ['Background', 'Transparent'], ['Cursor', 'Hand']];
  const listBg = brushOf(list, 'background-color', 'lb.Background'), listBd = brushOf(list, 'border-top-color', 'lb.Border');
  const listPad = pad(list), listBw = fmt(px(list.L['border-top-width']) ?? 1);
  const chevFg = brushOf(chev, 'color', 'sel.Chevron');
  const hoverBd = brushOf(hover, 'border-top-color', 'sel.Hover.Border'), focusBd = brushOf(focus, 'border-top-color', 'sel.Focus.Border');
  const itemHoverBg = brushOf(itemHover, 'background-color', 'opt.Hover.Background'), itemOnBg = brushOf(itemOn, 'background-color', 'opt.On.Background'), itemOnFg = brushOf(itemOn, 'color', 'opt.On.Text');
  const chevron = (caps) => `<Path Grid.Column="1" Margin="8,0,0,0" Width="16" Height="16" ${glyph16('chevron-down')} Stroke="${chevFg}" ${caps} IsHitTestVisible="False"/>`;
  const wpf = [
    `  <Style x:Key="Vs.sel.item" TargetType="ComboBoxItem">`, ...setterLines(itemSetters, '    '),
    `    <Setter Property="vs:Vs.CornerRadius" Value="${ir}"/>`,
    '    <Setter Property="Template">', '      <Setter.Value>', '        <ControlTemplate TargetType="ComboBoxItem">',
    '          <Border x:Name="Bd" Background="{TemplateBinding Background}" CornerRadius="{TemplateBinding vs:Vs.CornerRadius}" Padding="{TemplateBinding Padding}">',
    '            <ContentPresenter VerticalAlignment="Center"/>', '          </Border>',
    '          <ControlTemplate.Triggers>',
    `            <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Bd" Property="Background" Value="${itemHoverBg}"/></Trigger>`,
    `            <Trigger Property="IsSelected" Value="True"><Setter TargetName="Bd" Property="Background" Value="${itemOnBg}"/><Setter Property="Foreground" Value="${itemOnFg}"/></Trigger>`,
    '          </ControlTemplate.Triggers>', '        </ControlTemplate>', '      </Setter.Value>', '    </Setter>', '  </Style>',
    `  <Style x:Key="Vs.sel" TargetType="ComboBox">`, ...setterLines(faceSetters, '    '),
    `    <Setter Property="vs:Vs.CornerRadius" Value="${r}"/>`,
    '    <Setter Property="ItemContainerStyle" Value="{StaticResource Vs.sel.item}"/>',
    ...FOCUS_WPF('    '),
    '    <Setter Property="Template">', '      <Setter.Value>', '        <ControlTemplate TargetType="ComboBox">',
    '          <Grid>',
    '            <Border x:Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding vs:Vs.CornerRadius}" Padding="{TemplateBinding Padding}">',
    '              <Grid>', '                <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>',
    '                <ContentPresenter Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}" VerticalAlignment="Center" IsHitTestVisible="False"/>',
    `                ${chevron('StrokeStartLineCap="Square" StrokeEndLineCap="Square"')}`,
    '              </Grid>', '            </Border>',
    '            <ToggleButton Focusable="False" ClickMode="Press" IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">',
    '              <ToggleButton.Template><ControlTemplate TargetType="ToggleButton"><Border Background="Transparent"/></ControlTemplate></ToggleButton.Template>',
    '            </ToggleButton>',
    '            <Popup x:Name="PART_Popup" vs:Vs.Enters="True" IsOpen="{TemplateBinding IsDropDownOpen}" Placement="Bottom" VerticalOffset="4" AllowsTransparency="True" Focusable="False" PopupAnimation="None">',
    `              <Border Background="${listBg}" BorderBrush="${listBd}" BorderThickness="${listBw}" CornerRadius="${lr}" Padding="${listPad}" MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}">`,
    '                <ScrollViewer MaxHeight="{TemplateBinding MaxDropDownHeight}"><ItemsPresenter/></ScrollViewer>',
    '              </Border>', '            </Popup>', '          </Grid>',
    '          <ControlTemplate.Triggers>',
    `            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Bd" Property="BorderBrush" Value="${hoverBd}"/></Trigger>`,
    `            <Trigger Property="IsDropDownOpen" Value="True"><Setter TargetName="Bd" Property="BorderBrush" Value="${focusBd}"/></Trigger>`,
    '            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger>',
    '          </ControlTemplate.Triggers>', '        </ControlTemplate>', '      </Setter.Value>', '    </Setter>', '  </Style>',
  ];
  const av = [
    '  <Style Selector="ComboBox.sel">', ...setterLines([...faceSetters, ['CornerRadius', r], ['VerticalAlignment', 'Center']], '    '),
    ...FOCUS_AV('    '),
    '    <Setter Property="Template">', '      <ControlTemplate>', '        <Panel>',
    '          <Border Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding CornerRadius}" Padding="{TemplateBinding Padding}">',
    '            <Grid ColumnDefinitions="*,Auto">',
    '              <TextBlock Text="{TemplateBinding PlaceholderText}" Foreground="{DynamicResource Vs.Brush.Mute}" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" IsVisible="{TemplateBinding SelectionBoxItem, Converter={x:Static ObjectConverters.IsNull}}"/>',
    '              <ContentControl Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}" VerticalAlignment="Center" Focusable="False"/>',
    `              ${chevron('StrokeLineCap="Square"')}`,
    '            </Grid>', '          </Border>',
    '          <Popup Name="PART_Popup" IsOpen="{TemplateBinding IsDropDownOpen, Mode=TwoWay}" PlacementTarget="Bd" Placement="BottomEdgeAlignedLeft" VerticalOffset="4" IsLightDismissEnabled="True" InheritsTransform="True" MinWidth="{Binding Bounds.Width, RelativeSource={RelativeSource TemplatedParent}}">',
    `            <Border Background="${listBg}" BorderBrush="${listBd}" BorderThickness="${listBw}" CornerRadius="${lr}" Padding="${listPad}" BoxShadow="{DynamicResource Vs.Shadow.Lift}">`,
    '              <ScrollViewer MaxHeight="{TemplateBinding MaxDropDownHeight}"><ItemsPresenter Name="PART_ItemsPresenter" ItemsPanel="{TemplateBinding ItemsPanel}"/></ScrollViewer>',
    '            </Border>', '          </Popup>', '        </Panel>', '      </ControlTemplate>', '    </Setter>', '  </Style>',
    `  <Style Selector="ComboBox.sel:pointerover /template/ Border#Bd"><Setter Property="BorderBrush" Value="${hoverBd}"/></Style>`,
    `  <Style Selector="ComboBox.sel:dropdownopen /template/ Border#Bd"><Setter Property="BorderBrush" Value="${focusBd}"/></Style>`,
    '  <Style Selector="ComboBox.sel:disabled"><Setter Property="Opacity" Value="0.4"/></Style>',
    '  <Style Selector="ComboBox.sel ComboBoxItem">', ...setterLines([...itemSetters, ['CornerRadius', ir]], '    '),
    '    <Setter Property="Template">', '      <ControlTemplate>',
    '        <Border Name="Bd" Background="{TemplateBinding Background}" CornerRadius="{TemplateBinding CornerRadius}" Padding="{TemplateBinding Padding}">',
    '          <ContentPresenter Content="{TemplateBinding Content}" ContentTemplate="{TemplateBinding ContentTemplate}" VerticalAlignment="Center"/>',
    '        </Border>', '      </ControlTemplate>', '    </Setter>', '  </Style>',
    // Fluent colours the presenter of an item by state; the row's own Border does that here.
    `  <Style Selector="${[':pointerover', ':pressed', ':selected', ':disabled'].map((st) => `ComboBox.sel ComboBoxItem${st} /template/ ContentPresenter`).join(', ')}"><Setter Property="Background" Value="Transparent"/></Style>`,
    `  <Style Selector="ComboBox.sel ComboBoxItem:pointerover /template/ Border#Bd"><Setter Property="Background" Value="${itemHoverBg}"/></Style>`,
    `  <Style Selector="ComboBox.sel ComboBoxItem:selected /template/ Border#Bd"><Setter Property="Background" Value="${itemOnBg}"/></Style>`,
    `  <Style Selector="ComboBox.sel ComboBoxItem:selected"><Setter Property="Foreground" Value="${itemOnFg}"/></Style>`,
  ];
  return { wpf: wpf.join('\n'), avalonia: av.join('\n') };
}

// A control that fills its line, up to a max-width: XAML would centre a
// capped stretch, so it takes the max-width and sits at the line start.
function fillLine(node, cs) {
  if (!/^inline/.test(cs.display || 'block') || cs.width === '100%') {
    const max = px(cs['max-width']);
    Object.assign(node.a, max != null ? { Width: fmt(max), HorizontalAlignment: 'Left' } : { HorizontalAlignment: 'Stretch' });
  }
}

/** A select face with its listbox of options: a ComboBox. */
function selectNode(n, path, conv) {
  const list = conv.find((e) => e.attrs?.role === 'listbox');
  const opts = list ? elements(list).filter((e) => e.attrs.role === 'option') : [];
  if (!opts.length) return null;
  const text = (e) => textOf(e).replace(/\s+/g, ' ').trim();
  const node = { t: 'ComboBox', a: {}, style: ['sel'], c: opts.map((o) => ({ t: 'ComboBoxItem', a: {}, content: text(o), c: [] })) };
  const on = opts.findIndex((o) => o.attrs['aria-selected'] === 'true');
  if (on >= 0) node.a.SelectedIndex = String(on);
  const cs = computed([{ tag: 'html' }, { tag: 'body' }, ...path]);
  fillLine(node, cs);
  conv.uses.add('Vs.sel');
  return node;
}

/** Slider: the .sld track, fill and thumb on a native Slider. */
function sliderStyles() {
  const root = { tag: 'div', cls: ['sld'], attrs: { role: 'slider' } };
  const sld = both([root]);
  const part = (cls, hover) => both([hover ? { ...root, pseudo: ['hover'] } : root, { tag: 'i', cls: [cls] }]);
  const tk = part('tk'), fl = part('fl'), th = part('th'), thHover = part('th', true);
  const h = fmt(px(sld.L.height) ?? 22);
  const tkH = fmt(px(tk.L.height) ?? 2);
  const size = px(th.L.width) ?? 16, half = fmt(size / 2);
  const r = fmt(th.L['border-radius'] === '50%' ? size / 2 : px(th.L['border-radius']) ?? 0);
  const bw = fmt(px(th.L['border-top-width']) ?? 2);
  const ring = /0(?:px)?\s+0(?:px)?\s+0(?:px)?\s+([\d.]+)px\s+(.+)$/.exec(thHover.L['box-shadow'] || '');
  const ringD = /0(?:px)?\s+0(?:px)?\s+0(?:px)?\s+[\d.]+px\s+(.+)$/.exec(thHover.D['box-shadow'] || '');
  const ringW = ring ? +ring[1] : 0;
  const ringBrush = ring ? `{DynamicResource ${brushKey(ring[2], ringD ? ringD[1] : ring[2], 'sld.Ring')}}` : 'Transparent';
  const trackBg = brushOf(tk, 'background-color', 'sld.Track'), fillBg = brushOf(fl, 'background-color', 'sld.Fill');
  const knobBg = brushOf(th, 'background-color', 'sld.Thumb'), knobBd = brushOf(th, 'border-top-color', 'sld.Thumb.Border');
  // The thumb's centre sits on the value, overhanging the ends by half its
  // width, as on the web: the track runs half a thumb past each end.
  const knob = (name) => [
    `<Border ${name}="Ring" Margin="-${fmt(ringW)}" CornerRadius="${fmt(+r + ringW)}" ${name === 'Name' ? 'Background="{TemplateBinding Background}"' : `Background="${ringBrush}" Opacity="0"`}/>`,
    `<Border Background="${knobBg}" BorderBrush="${knobBd}" BorderThickness="${bw}" CornerRadius="${r}"/>`,
  ];
  const wpf = [
    '  <Style x:Key="Vs.sld" TargetType="Slider">',
    `    <Setter Property="Height" Value="${h}"/>`, '    <Setter Property="Cursor" Value="Hand"/>', ...FOCUS_WPF('    '),
    '    <Setter Property="Template">', '      <Setter.Value>', '        <ControlTemplate TargetType="Slider">',
    '          <Grid Background="Transparent">',
    `            <Border Height="${tkH}" Background="${trackBg}" VerticalAlignment="Center"/>`,
    // The colours of vs:SliderTrack.Brush lie over the track, and the fill is not there then.
    '            <Border Height="8" Background="{TemplateBinding vs:SliderTrack.Brush}" VerticalAlignment="Center"/>',
    `            <Track x:Name="PART_Track" Margin="-${half},0">`,
    '              <Track.DecreaseRepeatButton>',
    '                <RepeatButton Command="Slider.DecreaseLarge" Focusable="False"><RepeatButton.Template><ControlTemplate TargetType="RepeatButton">',
    `                  <Border Background="Transparent"><Border x:Name="Fill" Height="${tkH}" Margin="${half},0,0,0" Background="${fillBg}" VerticalAlignment="Center" Visibility="Collapsed"/></Border>`,
    '                  <ControlTemplate.Triggers><DataTrigger Binding="{Binding (vs:SliderTrack.Brush), RelativeSource={RelativeSource AncestorType=Slider}}" Value="{x:Null}"><Setter TargetName="Fill" Property="Visibility" Value="Visible"/></DataTrigger></ControlTemplate.Triggers>',
    '                </ControlTemplate></RepeatButton.Template></RepeatButton>',
    '              </Track.DecreaseRepeatButton>',
    '              <Track.IncreaseRepeatButton>',
    '                <RepeatButton Command="Slider.IncreaseLarge" Focusable="False"><RepeatButton.Template><ControlTemplate TargetType="RepeatButton"><Border Background="Transparent"/></ControlTemplate></RepeatButton.Template></RepeatButton>',
    '              </Track.IncreaseRepeatButton>',
    '              <Track.Thumb>',
    `                <Thumb Width="${fmt(size)}" Height="${fmt(size)}"><Thumb.Template><ControlTemplate TargetType="Thumb">`,
    `                  <Grid>${knob('x:Name').join('')}</Grid>`,
    '                  <ControlTemplate.Triggers>',
    '                    <DataTrigger Binding="{Binding IsMouseOver, RelativeSource={RelativeSource AncestorType=Slider}}" Value="True"><Setter TargetName="Ring" Property="Opacity" Value="1"/></DataTrigger>',
    '                  </ControlTemplate.Triggers>',
    '                </ControlTemplate></Thumb.Template></Thumb>',
    '              </Track.Thumb>', '            </Track>', '          </Grid>',
    '          <ControlTemplate.Triggers><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger></ControlTemplate.Triggers>',
    '        </ControlTemplate>', '      </Setter.Value>', '    </Setter>', '  </Style>',
  ];
  const av = [
    '  <Style Selector="Slider.sld">',
    `    <Setter Property="Height" Value="${h}"/>`, '    <Setter Property="Cursor" Value="Hand"/>', ...FOCUS_AV('    '),
    '    <Setter Property="Template">', '      <ControlTemplate>', '        <Grid Background="Transparent">',
    `          <Border Name="Line" Height="${tkH}" Background="${trackBg}" VerticalAlignment="Center"/>`,
    `          <Track Name="PART_Track" Margin="-${half},0" Orientation="Horizontal" Minimum="{TemplateBinding Minimum}" Maximum="{TemplateBinding Maximum}" Value="{TemplateBinding Value, Mode=TwoWay}">`,
    '            <Track.DecreaseButton>',
    // Buttons shrink to their content unless told to stretch; the Track
    // only gives them the room.
    '              <RepeatButton Name="Fill" Focusable="False" HorizontalAlignment="Stretch" VerticalAlignment="Stretch"><RepeatButton.Template><ControlTemplate>',
    `                <Border Background="Transparent"><Border Height="${tkH}" Margin="${half},0,0,0" Background="${fillBg}" VerticalAlignment="Center"/></Border>`,
    '              </ControlTemplate></RepeatButton.Template></RepeatButton>',
    '            </Track.DecreaseButton>',
    '            <Track.IncreaseButton>',
    '              <RepeatButton Name="Rest" Focusable="False" HorizontalAlignment="Stretch" VerticalAlignment="Stretch"><RepeatButton.Template><ControlTemplate><Border Background="Transparent"/></ControlTemplate></RepeatButton.Template></RepeatButton>',
    '            </Track.IncreaseButton>',
    // The theme's Thumb clips to its box, which would hide the hover ring around the knob.
    `            <Thumb Name="Knob" Width="${fmt(size)}" Height="${fmt(size)}" ClipToBounds="False" Background="Transparent"><Thumb.Template><ControlTemplate><Panel>${knob('Name').join('')}</Panel></ControlTemplate></Thumb.Template></Thumb>`,
    '          </Track>', '        </Grid>', '      </ControlTemplate>', '    </Setter>', '  </Style>',
    `  <Style Selector="Slider.sld:pointerover /template/ Thumb#Knob"><Setter Property="Background" Value="${ringBrush}"/></Style>`,
    '  <Style Selector="Slider.sld:disabled"><Setter Property="Opacity" Value="0.4"/></Style>',
  ];
  return { wpf: wpf.join('\n'), avalonia: av.join('\n') };
}

/** A .sld with role="slider": a Slider with the same range and value. */
function sliderNode(n, path, conv) {
  const num = (k, d) => (Number.isFinite(parseFloat(n.attrs[k])) ? String(parseFloat(n.attrs[k])) : d);
  const node = { t: 'Slider', a: { Minimum: num('aria-valuemin', '0'), Maximum: num('aria-valuemax', '100'), Value: num('aria-valuenow', '50') }, style: ['sld'], c: [] };
  const cs = computed([{ tag: 'html' }, { tag: 'body' }, ...path]);
  fillLine(node, cs);
  if (n.attrs['aria-label']) node.a['AutomationProperties.Name'] = n.attrs['aria-label'];
  conv.uses.add('Vs.sld');
  return node;
}

export const HAND_STYLES = [choiceStyles, fieldStyles, selectStyles, sliderStyles];

// ---------- markup -> choice and field controls ----------

function choiceNode(n, path, conv) {
  // A .ch row with its box and label, or a lone box (a switch in a form row).
  const isBox = (c) => ['cbx', 'rdo', 'swi'].some((k) => classes(c).includes(k));
  const boxEl = isBox(n) ? n : elements(n).find(isBox);
  const kind = ['cbx', 'rdo', 'swi'].find((k) => classes(boxEl).includes(k));
  const label = n.children.filter((c) => c !== boxEl).map((c) => (c.tag === '#text' ? c.text : '')).join('').replace(/\s+/g, ' ').trim();
  const on = classes(boxEl).includes('on') || boxEl.attrs['aria-checked'] === 'true';
  const node = { t: kind === 'rdo' ? 'RadioButton' : 'CheckBox', a: {}, style: [kind], c: [] };
  if (on) node.a.IsChecked = 'True';
  if (classes(n).includes('dis')) node.a.IsEnabled = 'False';
  if (label) node.content = label;
  else if (boxEl.attrs['aria-label']) node.a['AutomationProperties.Name'] = boxEl.attrs['aria-label'];
  conv.uses.add(`Vs.${kind}`);
  return node;
}

function fieldNode(n, path, conv) {
  const kids = n.children.filter((c) => c.tag !== '#text' || c.text.trim());
  const inputAt = kids.findIndex((c) => c.tag === 'input' || c.tag === 'textarea');
  const input = kids[inputAt];
  const multi = input.tag === 'textarea';
  const node = { t: 'TextBox', a: {}, style: multi ? ['iw', 'area'] : ['iw'], c: [] };
  const ph = input.attrs.placeholder;
  if (ph) { node.a.PlaceholderText = { av: ph }; node.a['vs:Vs.Placeholder'] = { wpf: ph }; }
  if (input.attrs.value) node.a.Text = input.attrs.value;
  if (input.attrs['aria-label']) node.a['AutomationProperties.Name'] = input.attrs['aria-label'];
  if (input.attrs.disabled != null) node.a.IsEnabled = 'False';
  const side = (list, av, wpf) => {
    const els = list.filter((c) => c.tag !== '#text');
    if (!els.length) return;
    const entry = { tag: n.tag, cls: classes(n), attrs: n.attrs };
    // Several items on one side (the chips of a tag field) sit in a row, spaced by the well's gap.
    const parts = els.map((el, i) => conv.node(el, [...path.slice(0, -1), entry], {}, false, { index: i, count: els.length })).filter(Boolean);
    if (!parts.length) return;
    const wellGap = px(computed([...PAGE_PATH, ...path]).gap) ?? 8;
    const x = parts.length === 1 ? parts[0] : { t: 'StackPanel', a: { Orientation: 'Horizontal' }, gap: { Horizontal: wellGap }, c: parts.map((p) => ({ ...p, a: { ...p.a, VerticalAlignment: 'Center' } })) };
    // The browser spaces these with their own margins and the well's padding.
    const cs = computed([...PAGE_PATH, ...path, { tag: els[0].tag, cls: classes(els[0]), attrs: els[0].attrs }]);
    const ml = px(cs['margin-left']) ?? 0, mr = px(cs['margin-right']) ?? 0;
    const isLeft = av === 'InnerLeftContent';
    x.a.Margin = isLeft ? `${fmt(ml || 12)},0,${fmt(mr)},0` : `${fmt(ml)},0,${fmt(mr || 12)},0`;
    node.slots ??= { avalonia: {}, wpf: {} };
    node.slots.avalonia[`TextBox.${av}`] = x;
    node.slots.wpf[wpf] = x;
  };
  // Where its context resizes the field (a compact inspector row), say so
  // on the field itself: the style holds the plain form field.
  if (!multi) {
    const ref = [...PAGE_PATH, { tag: 'label', cls: ['fld'] }, { tag: 'span', cls: ['iw'] }];
    const here = [...PAGE_PATH, ...path];
    const tag = { tag: 'input', attrs: { type: 'text' } };
    const [W, I, rW, rI] = [computed(here), computed([...here, { ...tag, cls: classes(input), attrs: input.attrs }]), computed(ref), computed([...ref, tag])];
    const height = (w, i) => px(w.height) ?? px(w['min-height']) ?? px(i.height);
    if (height(W, I) !== height(rW, rI) && height(W, I) != null) node.a.Height = fmt(height(W, I));
    if (I['font-size'] !== rI['font-size'] && px(I['font-size']) != null) node.a.FontSize = fmt(px(I['font-size']));
  }
  if (classes(n).includes('tags')) tagList(n, path, conv, node, kids.slice(0, inputAt));
  else side(kids.slice(0, inputAt), 'InnerLeftContent', 'vs:Vs.Leading');
  side(kids.slice(inputAt + 1), 'InnerRightContent', 'vs:Vs.Trailing');
  conv.uses.add(`Vs.${node.style.join('.')}`);
  return node;
}

