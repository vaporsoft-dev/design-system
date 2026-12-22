// Interactive controls: how snippet markup maps to a XAML control, and the
// WPF and Avalonia styles that make that control look like the CSS.
//
// Every value in the styles is read from the CSS (css.mjs) for each class
// combination and state, so the themes follow css/src on every build. Only
// the control templates (which XAML parts draw what) are written here.

import { classes, elements } from './html.mjs';
import { computed, px } from './css.mjs';
import { brushKey, fontKey, fontWeight } from './resources.mjs';
import { styleKey } from './writer.mjs';

const fmt = (n) => String(Math.round(n * 100) / 100);
const product = (axes) => axes.reduce((acc, axis) => acc.flatMap((c) => [c, ...axis.map((v) => [...c, v])]), [[]]);

// ---------- CSS -> control properties ----------

function sides(cs, kind) {
  const v = ['left', 'top', 'right', 'bottom'].map((s) =>
    kind === 'border' ? (/none|hidden/.test(cs[`border-${s}-style`] || 'none') ? 0 : px(cs[`border-${s}-width`]) ?? 0) : px(cs[`${kind}-${s}`]) ?? 0,
  );
  return v.every((x) => x === v[0]) ? fmt(v[0]) : v.map(fmt).join(',');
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
  p.BorderBrush = b('border-top-color', 'Border', filter);
  p.BorderThickness = sides(L, 'border');
  p.Foreground = b('color', 'Text');
  p.Padding = sides(L, 'padding');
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

const DEFAULTS = { Opacity: '1', RenderTransform: { translateY: 0 }, BorderThickness: '0', Padding: '0' };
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
const FOCUS_AV = (indent) => [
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
    ...boxTemplateWpf(i, fmt(px(computed([{ tag: 'button', cls: ['btn'] }])['border-radius']) ?? 0), 'ButtonBase'),
  ],
  avBase() {
    return [
      `  <Style Selector=":is(Button).btn">`,
      `    <Setter Property="HorizontalContentAlignment" Value="Center"/>`,
      `    <Setter Property="VerticalContentAlignment" Value="Center"/>`,
      `    <Setter Property="Cursor" Value="Hand"/>`,
      `    <Setter Property="CornerRadius" Value="${fmt(px(computed([{ tag: 'button', cls: ['btn'] }])['border-radius']) ?? 0)}"/>`,
      ...FOCUS_AV('    '),
      ...boxTemplateAv('    '),
      `  </Style>`,
    ];
  },
};
button.avType = ':is(Button)';

export const FAMILIES = [button];

// ---------- snippet markup -> controls ----------

const BUTTON_AXES = new Set(button.axes.flat());

function buttonNode(n, path, conv) {
  const cls = classes(n);
  const pressed = cls.includes('on') || n.attrs['aria-pressed'] === 'true';
  const style = ['btn', ...button.axes.flatMap((axis) => axis.filter((v) => cls.includes(v)))];
  const unknown = cls.filter((k) => k !== 'btn' && k !== 'on' && !BUTTON_AXES.has(k));
  if (unknown.length) return null;
  const cs = computed([{ tag: 'html' }, { tag: 'body' }, ...path]);
  const kids = [];
  for (const c of n.children) {
    if (c.tag === '#text') {
      const t = c.text.replace(/\s+/g, ' ').trim();
      if (t) kids.push({ t: 'TextBlock', a: {}, runs: [{ text: cs['text-transform'] === 'uppercase' ? t.toUpperCase() : t, a: {} }] });
    } else {
      const x = conv.node(c, path, {});
      if (x) kids.push(x);
    }
  }
  const node = { t: pressed || n.attrs['aria-pressed'] ? 'ToggleButton' : 'Button', a: {}, style, c: [] };
  if (pressed) node.a.IsChecked = 'True';
  // Where the markup's context changes the button (a button group squares
  // inner corners and overlaps borders), say so on the button itself.
  const alone = computed([{ tag: 'html' }, { tag: 'body' }, { tag: n.tag, cls }]);
  const r = (v) => (v || '0').split(/\s+/).map((x) => fmt(px(x) ?? 0));
  if (cs['border-radius'] !== alone['border-radius']) {
    const [tl, tr = tl, br = tl, bl = tr] = r(cs['border-radius']);
    node.a.CornerRadius = { av: [tl, tr, br, bl].join(','), wpf: null };
    node.a['vs:Vs.CornerRadius'] = { wpf: [tl, tr, br, bl].join(','), av: null };
  }
  const ml = px(cs['margin-left']), mt = px(cs['margin-top']);
  if (ml || mt) node.a.Margin = `${fmt(ml ?? 0)},${fmt(mt ?? 0)},0,0`;
  if (n.attrs.disabled != null || n.attrs['aria-disabled'] === 'true' || cls.includes('dis')) node.a.IsEnabled = 'False';
  if (n.attrs['aria-label'] && !kids.some((k) => k.t === 'TextBlock')) node.a['AutomationProperties.Name'] = n.attrs['aria-label'];
  if (kids.length === 1 && kids[0].t === 'TextBlock') node.content = kids[0].runs[0].text;
  else if (kids.length === 1) node.c = kids;
  else if (kids.length) node.c = [{ t: 'StackPanel', a: { Orientation: 'Horizontal' }, gap: { Horizontal: px(cs.gap) ?? 0 }, c: kids.map((k) => ({ ...k, a: { ...k.a, VerticalAlignment: 'Center' } })) }];
  conv.uses.add(styleKey(style));
  return node;
}

/** Map a snippet element to a control node. With conv = null, only tests. */
export function matchControl(n, path, conv) {
  const cls = classes(n);
  if ((n.tag === 'button' || n.tag === 'a') && cls.includes('btn')) {
    if (!conv) return true;
    return buttonNode(n, path, conv);
  }
  return conv ? null : false;
}
