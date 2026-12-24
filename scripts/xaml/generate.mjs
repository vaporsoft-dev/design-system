// Generates XAML resource dictionaries for WPF, WinUI 3 and Avalonia from
// tokens/tokens.json and the icon set. Run with `npm run xaml`.
//
// Output (platforms/xaml/<framework>/):
//   Colors.Light / Colors.Dark   colours and brushes, swap one for the other (WPF, Avalonia)
//   Theme                        both colour sets in ThemeDictionaries (WinUI 3, Avalonia)
//   Tokens                       fonts, type sizes, spacing, radii, shadows, text styles
//   Text (Avalonia)              text styles as classes: <TextBlock Classes="h1"/>
//   Glyphs                       one-colour glyphs that follow Foreground
//   Icons.Light / Icons.Dark     full-colour file, folder, place and app icons
//
// Nothing here changes a token: every value is copied from the token source.

import fs from 'node:fs';
import path from 'node:path';
import { halfLeading, tooLow } from './line-height.mjs';
import { winuiControls } from './controls-winui.mjs';
import { fileURLToPath } from 'node:url';
import { parseSvg, flatten, toXamlPath, fmt } from './svg.mjs';
import { textLayout } from './text.mjs';
import { buildControls } from './build-controls.mjs';
import { derivedBrushes } from './resources.mjs';
import { brushXaml } from './paint.mjs';
import { argb, iconData } from './icon-data.mjs';
import { kitCode } from './kit-code.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '../..');
const OUT = path.join(repo, 'platforms/xaml');
const read = (p) => fs.readFileSync(path.join(repo, p), 'utf8');

const tokens = JSON.parse(read('tokens/tokens.json'));
const manifest = JSON.parse(read('icons/manifest.json'));
const layoutText = textLayout(JSON.parse(fs.readFileSync(path.join(here, 'text-outlines.json'), 'utf8')));
const pkg = JSON.parse(read('package.json'));

// ---------- helpers ----------

const pascal = (s) => s.replace(/(^|-)([a-z0-9])/g, (_, __, c) => c.toUpperCase());
const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const px = (v) => parseFloat(v);
const WEIGHTS = { 100: 'Thin', 200: 'ExtraLight', 300: 'Light', 400: 'Normal', 500: 'Medium', 600: 'SemiBold', 700: 'Bold', 800: 'ExtraBold', 900: 'Black' };


function rgbaToArgb(css) {
  const m = /rgba?\(([^)]+)\)/.exec(css);
  if (!m) throw new Error(`not an rgba colour: ${css}`);
  const [r, g, b, a = 1] = m[1].split(',').map((v) => parseFloat(v));
  const hex = '#' + [r, g, b].map((v) => v.toString(16).padStart(2, '0')).join('');
  return argb(hex, a);
}

// CSS font stack -> XAML font family list. Generic CSS keywords are dropped
// and replaced with the matching Windows face so text never falls back to a
// serif. WPF and Avalonia take the first face from the package's own files, one
// folder per family so an app only loads the families it shows; WinUI apps add
// the files themselves (platforms/xaml/README.md).
const GENERIC = { 'sans-serif': 'Segoe UI', 'system-ui': 'Segoe UI', '-apple-system': null, monospace: 'Cascadia Mono, Consolas', 'ui-monospace': null, serif: null };
function fontFamily(stack, fw = {}) {
  const out = [];
  for (const raw of stack.split(',')) {
    const name = raw.trim().replace(/^['"]|['"]$/g, '');
    const mapped = name in GENERIC ? GENERIC[name] : name;
    if (!mapped) continue;
    for (const n of mapped.split(', ')) if (!out.includes(n)) out.push(n);
  }
  if (fw.pack) out[0] = fw.pack(out[0].replaceAll(' ', ''), out[0]);
  return out.join(', ');
}

// Parse a CSS box-shadow list into [{x, y, blur, spread, color}] (px units).
function shadows(css) {
  if (css === 'none') return [];
  return css.split(/,(?![^(]*\))/).map((part) => {
    const color = /rgba?\([^)]*\)|#[0-9a-f]{3,8}/i.exec(part)[0];
    const nums = part.replace(color, '').trim().split(/\s+/).map(px);
    const [x, y, blur = 0, spread = 0] = nums;
    return { x, y, blur, spread, color: color.startsWith('#') ? argb(color) : rgbaToArgb(color) };
  });
}

// ---------- frameworks ----------

const PRESENTATION = 'http://schemas.microsoft.com/winfx/2006/xaml/presentation';
const X = 'http://schemas.microsoft.com/winfx/2006/xaml';

const FRAMEWORKS = {
  wpf: {
    ext: 'xaml',
    ns: `xmlns="${PRESENTATION}" xmlns:x="${X}" xmlns:sys="clr-namespace:System;assembly=mscorlib"`,
    dbl: 'sys:Double',
    res: 'DynamicResource',
    caps: (cap, join) => `StrokeStartLineCap="${cap}" StrokeEndLineCap="${cap}" StrokeLineJoin="${join}"`,
    swap: true,
    pack: (dir, name) => `pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Fonts/${dir}/#${name}`,
  },
  winui: {
    ext: 'xaml',
    ns: `xmlns="${PRESENTATION}" xmlns:x="${X}" xmlns:vs="using:Vaporsoft"`,
    dbl: 'x:Double',
    res: 'StaticResource',
    caps: (cap, join) => `StrokeStartLineCap="${cap}" StrokeEndLineCap="${cap}" StrokeLineJoin="${join}"`,
    themeDictionaries: true,
    pack: (dir, name) => `ms-appx:///Vaporsoft.DesignSystem.WinUI/Fonts/${dir}.ttc#${name}`,
  },
  avalonia: {
    ext: 'axaml',
    ns: `xmlns="https://github.com/avaloniaui" xmlns:x="${X}"`,
    dbl: 'x:Double',
    res: 'DynamicResource',
    caps: (cap, join) => `StrokeLineCap="${cap}" StrokeJoin="${join}"`,
    swap: true,
    themeDictionaries: true,
    pack: (dir, name) => `avares://Vaporsoft.Fonts${dir === 'NotoSansJP' ? '.Japanese' : ''}/${dir}#${name}`,
  },
};

const header = (fw, what) =>
  `<!-- Vaporsoft design system ${pkg.version}: ${what}.\n     Generated by scripts/xaml/generate.mjs from tokens/tokens.json. Do not edit. -->\n`;
const dictionary = (fw, what, body) => `${header(fw, what)}<ResourceDictionary ${fw.ns}>\n${body}</ResourceDictionary>\n`;

// ---------- colours ----------

const colorTokens = tokens.color.tokens;
const scrim = { light: 0.48, dark: 0.64 }; // .scrim in css/src/00-base.css

function colorEntries(theme, indent, fw) {
  const lines = [];
  for (const t of colorTokens) {
    const k = pascal(t.name);
    lines.push(`<Color x:Key="Vs.Color.${k}">${argb(t.value[theme])}</Color>`);
    lines.push(`<SolidColorBrush x:Key="Vs.Brush.${k}" Color="${argb(t.value[theme])}"/>`);
  }
  const overlay = colorTokens.find((t) => t.name === 'overlay').value[theme];
  lines.push(`<!-- Dialog scrim: overlay at ${scrim[theme] * 100}% -->`);
  lines.push(`<Color x:Key="Vs.Color.Scrim">${argb(overlay, scrim[theme])}</Color>`);
  lines.push(`<SolidColorBrush x:Key="Vs.Brush.Scrim" Color="${argb(overlay, scrim[theme])}"/>`);
  const derived = derivedBrushes();
  if (derived.length) lines.push('<!-- Colours the components mix from the tokens (color-mix, brightness) -->');
  // Gradients and patterns (snippet backgrounds, dashed edges) only where the snippets are: WPF and Avalonia.
  for (const [key, v] of derived) { const x = brushXaml(key, v[theme], fw); if (x) lines.push(...x.split("\n")); }
  return lines.map((l) => indent + l).join('\n') + '\n';
}

const fwName = (fw) => Object.keys(FRAMEWORKS).find((k) => FRAMEWORKS[k] === fw);

// WinUI 3 falls back to "Default" for the dark theme and high contrast;
// Avalonia names its variants Light and Dark.
function themeDictionaries(fw) {
  const darkKey = fw === FRAMEWORKS.winui ? 'Default' : 'Dark';
  const block = (theme, key) =>
    `    <ResourceDictionary x:Key="${key}">\n${colorEntries(theme, '      ', fwName(fw))}${fw === FRAMEWORKS.winui ? winuiParts(theme) : ''}    </ResourceDictionary>\n`;
  return (
    `  <ResourceDictionary.ThemeDictionaries>\n` +
    block('light', 'Light') +
    block('dark', darkKey) +
    `  </ResourceDictionary.ThemeDictionaries>\n`
  );
}

// ---------- tokens ----------

function tokenEntries(fw) {
  const L = [];
  const fam = tokens.type.families;
  L.push('  <!-- Font families. The package carries the fonts. -->');
  for (const [k, stack] of Object.entries(fam)) L.push(`  <FontFamily x:Key="Vs.Font.${pascal(k)}">${esc(fontFamily(stack, fw))}</FontFamily>`);

  L.push('  <!-- Type scale (px = device-independent pixels) -->');
  const styles = tokens.type.groups.flatMap((g) => g.styles);
  for (const s of styles) {
    const k = pascal(s.name);
    const size = px(s.fontSize);
    L.push(`  <${fw.dbl} x:Key="Vs.FontSize.${k}">${fmt(size)}</${fw.dbl}>`);
    L.push(`  <${fw.dbl} x:Key="Vs.LineHeight.${k}">${fmt(size * s.lineHeight)}</${fw.dbl}>`);
    L.push(`  <${fw.dbl} x:Key="Vs.LetterSpacing.${k}">${fmt(parseFloat(s.letterSpacing) * size)}</${fw.dbl}>`);
  }

  L.push(`  <!-- Spacing: ${esc(tokens.spacing.note)} -->`);
  for (const t of tokens.spacing.tokens) {
    const n = t.name.replace('space-', '');
    L.push(`  <${fw.dbl} x:Key="Vs.Space.${n}">${fmt(px(t.value))}</${fw.dbl}>`);
    L.push(`  <Thickness x:Key="Vs.Space.${n}.Thickness">${fmt(px(t.value))}</Thickness>`);
  }

  L.push(`  <!-- Radius: ${esc(tokens.radius.note)} -->`);
  for (const t of tokens.radius.tokens) {
    const k = pascal(t.name.replace('radius-', ''));
    if (t.value.endsWith('%')) {
      L.push(`  <!-- Vs.Radius.${k} (${t.value}) has no XAML value: use an Ellipse for radios and status dots. -->`);
      continue;
    }
    L.push(`  <CornerRadius x:Key="Vs.Radius.${k}">${fmt(px(t.value))}</CornerRadius>`);
  }

  L.push('  <!-- Shadows. Borders, not shadows: only floating layers lift. -->');
  const focus = shadows(tokens.shadow.tokens.find((t) => t.name === 'shadow-focus').value)[0];
  L.push(`  <Color x:Key="Vs.Color.FocusRing">${focus.color}</Color>`);
  L.push(`  <SolidColorBrush x:Key="Vs.Brush.FocusRing" Color="${focus.color}"/>`);
  L.push(`  <Thickness x:Key="Vs.FocusRing.Thickness">${fmt(focus.spread)}</Thickness>`);
  if (fw === FRAMEWORKS.avalonia) {
    for (const t of tokens.shadow.tokens) {
      const list = shadows(t.value);
      if (!list.length) continue;
      const v = list.map((s) => `${fmt(s.x)} ${fmt(s.y)} ${fmt(s.blur)} ${fmt(s.spread)} ${s.color}`).join(', ');
      L.push(`  <BoxShadows x:Key="Vs.Shadow.${pascal(t.name.replace('shadow-', ''))}">${v}</BoxShadows>`);
    }
  } else {
    L.push('  <!-- shadow-lift uses a negative spread, which this framework cannot draw exactly; the component themes recreate it. -->');
  }

  if (fw !== FRAMEWORKS.avalonia) {
    L.push('  <!-- Text styles: <TextBlock Style="{StaticResource Vs.Text.H1}"/> -->');
    for (const s of styles) L.push(textStyle(fw, s));
  }
  return L.join('\n') + '\n';
}

function textStyle(fw, s) {
  const k = pascal(s.name);
  const size = px(s.fontSize);
  const setters = [
    ['FontFamily', `{${fw.res} Vs.Font.${pascal(s.family)}}`],
    ['FontSize', fmt(size)],
    ['FontWeight', WEIGHTS[s.fontWeight]],
    ['LineHeight', fmt(size * s.lineHeight)],
  ];
  const room = halfLeading(pascal(s.family), size, size * s.lineHeight);
  // WinUI: the first line as high as the font makes it, the next ones a line height further, and the room of CSS round them.
  if (fw === FRAMEWORKS.winui && room > 0) setters.push(['LineStackingStrategy', 'BaselineToBaseline'], ['Padding', `0,${fmt(room)}`]);
  else setters.push(['LineStackingStrategy', 'BlockLineHeight']);
  const low = tooLow(pascal(s.family), size, size * s.lineHeight);
  if (low && fw === FRAMEWORKS.wpf) setters.push(['RenderTransform', `1,0,0,1,0,${-low}`]);
  // WinUI rounds the baseline itself down by up to a pixel.
  const down = -low - 1;
  const shift = down > 0 && fw === FRAMEWORKS.winui && room <= 0 ? `\n    <Setter Property="RenderTransform"><Setter.Value><TranslateTransform Y="${down}"/></Setter.Value></Setter>` : '';
  const em = parseFloat(s.letterSpacing);
  if (em && fw === FRAMEWORKS.winui) setters.push(['CharacterSpacing', String(Math.round(em * 1000))]);
  if (s.color) setters.push(['Foreground', `{${fw === FRAMEWORKS.winui ? 'ThemeResource' : 'DynamicResource'} Vs.Brush.${pascal(s.color)}}`], s.family === 'body' ? ['TextWrapping', 'Wrap'] : ['VerticalAlignment', 'Center']);
  const note = em && fw === FRAMEWORKS.wpf ? `\n    <!-- letter-spacing ${s.letterSpacing}: WPF TextBlock has no letter spacing. -->` : '';
  return (
    `  <Style x:Key="Vs.Text.${k}" TargetType="TextBlock">${note}\n` +
    setters.map(([p, v]) => `    <Setter Property="${p}" Value="${v}"/>`).join('\n') +
    `${shift}\n  </Style>`
  );
}

// Class -> colour. invert is for text on Ink.
const TEXT_COLOURS = [['ink', 'Ink'], ['soft', 'Soft'], ['mute', 'Mute'], ['carmine', 'Carmine'], ['ok', 'Ok'], ['warn', 'Warn'], ['danger', 'Danger'], ['info', 'Info'], ['invert', 'Bg']];

function avaloniaTextStyles(fw) {
  const styles = tokens.type.groups.flatMap((g) => g.styles);
  const body = styles
    .map((s) => {
      const size = px(s.fontSize);
      const setters = [
        ['FontFamily', `{DynamicResource Vs.Font.${pascal(s.family)}}`],
        ['FontSize', fmt(size)],
        ['FontWeight', WEIGHTS[s.fontWeight]],
        ['LineHeight', fmt(size * s.lineHeight)],
      ];
      const em = parseFloat(s.letterSpacing);
      if (em) setters.push(['LetterSpacing', fmt(em * size)]);
      if (s.color) setters.push(['Foreground', `{DynamicResource Vs.Brush.${pascal(s.color)}}`]);
      if (s.color) setters.push(s.family === 'body' ? ['TextWrapping', 'Wrap'] : ['VerticalAlignment', 'Center']);
      // Lines closer together than the letters are tall: let the tails of g and y show.
      if (s.lineHeight < 1.3) setters.push(['ClipToBounds', 'False']);
      return (
        `  <Style Selector="TextBlock.${s.name}">\n` +
        setters.map(([p, v]) => `    <Setter Property="${p}" Value="${v}"/>`).join('\n') +
        `\n  </Style>`
      );
    })
    .join('\n');
  const colours = TEXT_COLOURS.map(([cls, key]) => `  <Style Selector="TextBlock.${cls}"><Setter Property="Foreground" Value="{DynamicResource Vs.Brush.${key}}"/></Style>`).join('\n');
  const strong = '  <Style Selector="TextBlock.strong"><Setter Property="FontWeight" Value="SemiBold"/></Style>';
  return `${header(fw, 'text styles, used as <TextBlock Classes="h1"/>')}<Styles ${fw.ns}>\n${body}\n  <!-- A second class for another colour or weight: <TextBlock Classes="note danger"/> -->\n${colours}\n${strong}\n</Styles>\n`;
}

// ---------- icons ----------

const CAP = { butt: 'Flat', square: 'Square', round: 'Round' };
const JOIN = { miter: 'Miter', round: 'Round', bevel: 'Bevel', 'miter-clip': 'Miter', arcs: 'Miter' };

function brush(p) {
  if (p.kind === 'current') return '{TemplateBinding Foreground}';
  return argb(p.color, p.opacity);
}

function pathElement(fw, item) {
  const a = [`Data="${toXamlPath(item.segs, item.fillRule)}"`];
  if (item.fill) a.push(`Fill="${brush(item.fill)}"`);
  if (item.stroke) {
    a.push(`Stroke="${brush(item.stroke)}"`, `StrokeThickness="${fmt(item.strokeWidth)}"`);
    a.push(fw.caps(CAP[item.cap], JOIN[item.join]));
    if (JOIN[item.join] === 'Miter') a.push(`StrokeMiterLimit="${fmt(item.miter)}"`);
  }
  if (item.opacity < 1) a.push(`Opacity="${fmt(item.opacity)}"`);
  if (!item.clip) return `<Path ${a.join(' ')}/>`;
  const c = item.clip;
  const rect = [c.x0, c.y0, c.x1 - c.x0, c.y1 - c.y0].map(fmt).join(',');
  return `<Path ${a.join(' ')}><Path.Clip><RectangleGeometry Rect="${rect}"/></Path.Clip></Path>`;
}

function template(fw, key, icon) {
  return (
    `  <ControlTemplate x:Key="${key}" TargetType="ContentControl">\n` +
    `    <Viewbox><Canvas Width="${fmt(icon.width)}" Height="${fmt(icon.height)}">\n` +
    icon.items.map((it) => `      ${pathElement(fw, it)}\n`).join('') +
    `    </Canvas></Viewbox>\n  </ControlTemplate>\n`
  );
}

const cache = new Map();
function loadIcon(rel) {
  if (!cache.has(rel)) cache.set(rel, flatten(parseSvg(read(path.join('icons', rel))), { text: layoutText }));
  return cache.get(rel);
}

const sizeSuffix = (icon, size) => (size === icon.sizes[0] ? '' : `-${size}`);
const KEY_PREFIX = { Glyphs: 'Vs.Glyph', 'File icons': 'Vs.File', Folders: 'Vs.Folder', Places: 'Vs.Place', Apps: 'Vs.App' };

function iconVariants(filter) {
  const out = [];
  for (const icon of manifest.icons.filter(filter)) {
    const prefix = KEY_PREFIX[icon.set];
    if (!prefix) throw new Error(`unknown icon set ${icon.set}`);
    for (const size of icon.sizes) {
      const suffix = sizeSuffix(icon, size);
      out.push({ key: `${prefix}.${icon.name.replace(/^\./, '')}${suffix}`, icon, file: (theme) => (theme ? icon.path.replace('{theme}', theme) : icon.code).replace('{size}', suffix) });
    }
  }
  return out;
}

const glyphs = iconVariants((i) => i.set === 'Glyphs');
const colourIcons = iconVariants((i) => i.set !== 'Glyphs');

function glyphDictionary(fw) {
  let body = '  <!-- Glyphs follow the control\'s Foreground, like currentColor on the web.\n       <ContentControl Template="{StaticResource Vs.Glyph.search}" Width="24" Height="24"/> -->\n';
  for (const g of glyphs) {
    const icon = loadIcon(g.file());
    body += template(fw, g.key, icon);
    if (fw !== FRAMEWORKS.winui) {
      // Plain geometry for PathIcon and custom drawing. WinUI 3 cannot share
      // one Geometry between elements, so it gets templates only.
      for (const [part, pick] of [['Stroke', (it) => it.stroke], ['Fill', (it) => it.fill && !it.stroke]]) {
        const segs = icon.items.filter(pick).flatMap((it) => it.segs);
        if (segs.length) body += `  <StreamGeometry x:Key="${g.key}.${part}">${toXamlPath(segs)}</StreamGeometry>\n`;
      }
    }
  }
  return dictionary(fw, 'glyphs', body);
}

function iconDictionary(fw, theme) {
  let body = `  <!-- ${theme === 'light' ? 'Light' : 'Dark'} theme icons. Both files use the same keys.\n       <ContentControl Template="{StaticResource Vs.File.pdf}" Width="64" Height="64"/> -->\n`;
  for (const ic of colourIcons) body += template(fw, ic.key, loadIcon(ic.file(theme)));
  return dictionary(fw, `${theme} icons`, body);
}

// Avalonia draws every icon with vs:Icon from one compact file. These two keep
// the names of the resources that apps already use.
const iconResources = (fw, what) =>
  `${header(fw, what)}<ResourceDictionary ${fw.ns} xmlns:vs="using:Vaporsoft">\n  <ResourceDictionary.MergedDictionaries>\n    <vs:IconResources/>\n  </ResourceDictionary.MergedDictionaries>\n</ResourceDictionary>\n`;

// The one-line theme. Controls without a look of their own keep the look of
// Fluent, in the colours, corners and font of the design system.
const FLUENT = {
  Accent: 'carmine-fill', RegionColor: 'bg', ErrorText: 'danger',
  BaseHigh: 'ink', BaseMediumHigh: 'ink', BaseMedium: 'soft', BaseMediumLow: 'mute', BaseLow: 'line-strong',
  AltHigh: 'panel', AltMediumHigh: 'panel', AltMedium: 'panel', AltMediumLow: 'panel', AltLow: 'panel',
  ChromeLow: 'alt', ChromeMediumLow: 'panel', ChromeMedium: 'alt', ChromeHigh: 'line-strong', ChromeWhite: 'panel', ChromeGray: 'mute',
  ListLow: 'alt', ListMedium: 'well',
};
// The parts of Fluent's fields, pickers, calendar, split button and tree that a palette can't reach.
const states = (name, all) => Object.fromEntries(Object.entries(all).flatMap(([state, t]) => state.split(' ').map((s) => [name + (s === '-' ? '' : s), t])));
const FLUENT_PARTS = {
  ...states('TextControlBackground', { '- PointerOver Focused Disabled': 'well' }),
  ...states('TextControlBorderBrush', { '- Disabled': 'line-strong', 'PointerOver Focused': 'ink' }),
  ...states('TextControlPlaceholderForeground', { '- PointerOver Focused Disabled': 'mute' }),
  ...states('CalendarDatePickerBackground', { '- PointerOver Pressed Focused Disabled': 'well' }),
  ...states('CalendarDatePickerBorderBrush', { '- Disabled': 'line-strong', 'PointerOver Pressed': 'ink' }),
  ...states('DatePickerButtonBackground', { '- PointerOver Pressed Disabled': 'well' }),
  ...states('DatePickerButtonBorderBrush', { '- Disabled': 'line-strong', 'PointerOver Pressed': 'ink' }),
  ...states('TimePickerButtonBackground', { '- PointerOver Pressed Disabled': 'well' }),
  ...states('TimePickerButtonBorderBrush', { '- Disabled': 'line-strong', 'PointerOver Pressed': 'ink' }),
  DatePickerFlyoutPresenterHighlightFill: 'alt', TimePickerFlyoutPresenterHighlightFill: 'alt',
  CalendarViewTodayForeground: 'on-carmine', CalendarViewOutOfScopeForeground: 'mute',
  ...states('SplitButtonBackground', { '- Disabled': 'panel', PointerOver: 'alt', Pressed: 'well', 'Checked CheckedPointerOver CheckedPressed': 'ink' }),
  ...states('SplitButtonForeground', { '- PointerOver Pressed': 'ink', 'Checked CheckedPointerOver CheckedPressed': 'bg' }),
  ...states('SplitButtonBorderBrush', { '- PointerOver Pressed Disabled': 'line-strong', 'Checked CheckedPointerOver CheckedPressed': 'ink' }),
  ...states('TreeViewItemBackground', { 'PointerOver Pressed Selected SelectedPointerOver SelectedPressed SelectedDisabled': 'alt' }),
  ...states('HyperlinkButtonForeground', { '-': 'carmine', 'PointerOver Pressed': 'ink' }),
};
// WinUI 3 has the same parts, and lists, menus and boxes that differ from the rest of its look. The brushes that all
// its controls share are coloured in VaporsoftTheme.cs.
const WINUI_PARTS = {
  ...FLUENT_PARTS,
  ...states('TreeViewItemForeground', { '- PointerOver Pressed': 'soft', 'Selected SelectedPointerOver SelectedPressed': 'ink' }),
  ...states('TreeViewItemSelectionIndicatorForeground', { '- PointerOver Pressed': 'carmine' }),
  ...states('PipsPagerSelectionIndicatorForeground', { '-': 'line-strong', 'PointerOver Pressed': 'ink', Selected: 'carmine' }),
  ...states('ComboBoxBackground', { '- PointerOver Pressed Focused Disabled': 'well' }),
  ...states('ComboBoxBorderBrush', { '- Disabled': 'line-strong', 'PointerOver Pressed': 'ink' }),
  ComboBoxPlaceHolderForeground: 'mute', ComboBoxDropDownBackground: 'panel',
  MenuFlyoutPresenterBackground: 'panel', ToolTipBackgroundBrush: 'ink', ToolTipForegroundBrush: 'bg', ToolTipBorderBrush: 'ink',
  ...states('SliderThumbBackground', { '- PointerOver Pressed': 'carmine-fill' }), SliderOuterThumbBackground: 'carmine-fill', SliderThumbBorderBrush: 'carmine-fill',
  ...states('SliderTrackFill', { '- PointerOver Pressed': 'line-strong' }),
  ProgressBarBackground: 'line-strong', FlyoutPresenterBackground: 'panel', ContentDialogBackground: 'panel', ContentDialogTopOverlay: 'panel',
  InfoBarInformationalSeverityBackgroundBrush: 'panel', InfoBarSuccessSeverityBackgroundBrush: 'panel', InfoBarWarningSeverityBackgroundBrush: 'panel', InfoBarErrorSeverityBackgroundBrush: 'panel',
  NavigationViewExpandedPaneBackground: 'alt', NavigationViewDefaultPaneBackground: 'alt', NavigationViewContentBackground: 'bg',
};
const winuiColor = (name, theme) => argb(colorTokens.find((t) => t.name === name).value[theme]);
const winuiParts = (theme) => [
  "      <!-- The parts of WinUI's own controls that its shared brushes can't reach. -->",
  ...Object.entries(WINUI_PARTS).map(([k, name]) => `      <SolidColorBrush x:Key="${k}" Color="${winuiColor(name, theme)}"/>`),
].map((l) => `${l}\n`).join('');
function avaloniaTheme(fw) {
  const colour = (name, theme) => argb(colorTokens.find((t) => t.name === name).value[theme]);
  const palette = (key, theme) => `      <ColorPaletteResources x:Key="${key}" ${Object.entries(FLUENT).map(([k, name]) => `${k}="${colour(name, theme)}"`).join(' ')}/>\n`;
  const parts = (key, theme) => `        <ResourceDictionary x:Key="${key}">\n${Object.entries(FLUENT_PARTS).map(([k, name]) => `          <SolidColorBrush x:Key="${k}" Color="${colour(name, theme)}"/>\n`).join('')}        </ResourceDictionary>\n`;
  return `${header(fw, 'everything in one line, <Application.Styles><vs:VaporsoftTheme/></Application.Styles> with xmlns:vs="urn:vaporsoft"')}<Styles ${fw.ns} xmlns:vs="using:Vaporsoft" x:Class="Vaporsoft.VaporsoftTheme">
  <Styles.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <vs:IconResources/>
        <ResourceInclude Source="Vaporsoft.Theme.axaml"/>
        <ResourceInclude Source="Vaporsoft.Tokens.axaml"/>
      </ResourceDictionary.MergedDictionaries>
      <!-- The parts of Fluent that its palette can't reach. -->
      <ResourceDictionary.ThemeDictionaries>
${parts('Light', 'light')}${parts('Dark', 'dark')}      </ResourceDictionary.ThemeDictionaries>
    </ResourceDictionary>
  </Styles.Resources>
  <!-- Controls that have no look of their own below keep the look of Fluent, in the colours of the design system. -->
  <FluentTheme>
    <FluentTheme.Palettes>
${palette('Light', 'light')}${palette('Dark', 'dark')}    </FluentTheme.Palettes>
  </FluentTheme>
${['Text', 'Base', 'Controls', 'Chrome', 'Kit'].map((f) => `  <StyleInclude Source="Vaporsoft.${f}.axaml"/>`).join('\n')}
</Styles>
`;
}

// ---------- write ----------

function write(rel, text) {
  const file = path.join(OUT, rel);
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const old = fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : null;
  if (old !== text) fs.writeFileSync(file, text);
  return rel;
}

// Control styles and snippet conversions run first: they add the derived
// colours that the colour dictionaries below must hold.
const controls = buildControls(repo);

// One compact file with every icon, for vs:Icon on WPF and Avalonia.
const packed = iconData([
  ...glyphs.map((g) => ({ key: g.key.slice(3), light: loadIcon(g.file()) })),
  ...colourIcons.map((c) => ({ key: c.key.slice(3), light: loadIcon(c.file('light')), dark: loadIcon(c.file('dark')) })),
], JSON.parse(read('icons/words.json')));
const packedFile = path.join(OUT, 'shared/icons.bin');
if (!fs.existsSync(packedFile) || !fs.readFileSync(packedFile).equals(packed.bytes)) fs.writeFileSync(packedFile, packed.bytes);
for (const [rel, text] of kitCode()) write(rel, text);

const written = controls.files.map(([rel, text]) => write(path.relative(OUT, path.join(repo, rel)), text));
for (const [name, fw] of Object.entries(FRAMEWORKS)) {
  const f = (base) => `${name}/Vaporsoft.${base}.${fw.ext}`;
  if (fw.swap) {
    written.push(write(f('Colors.Light'), dictionary(fw, 'light colours', colorEntries('light', '  ', name))));
    written.push(write(f('Colors.Dark'), dictionary(fw, 'dark colours', colorEntries('dark', '  ', name))));
  }
  if (fw.themeDictionaries) written.push(write(f('Theme'), dictionary(fw, 'colours for both themes, following the app theme', themeDictionaries(fw))));
  written.push(write(f('Tokens'), dictionary(fw, 'type, spacing, radius and shadow tokens', tokenEntries(fw))));
  if (fw === FRAMEWORKS.avalonia) written.push(write(f('Text'), avaloniaTextStyles(fw)), write('avalonia/VaporsoftTheme.axaml', avaloniaTheme(fw)));
  if (fw === FRAMEWORKS.avalonia) {
    written.push(write(f('Glyphs'), iconResources(fw, 'glyphs by key, for apps that do not use vs:Icon')));
    for (const theme of ['Light', 'Dark']) written.push(write(f(`Icons.${theme}`), iconResources(fw, 'icons by key, for apps that do not use vs:Icon. They follow the theme')));
    continue;
  }
  written.push(write(f('Glyphs'), glyphDictionary(fw)));
  written.push(write(f('Icons.Light'), iconDictionary(fw, 'light')));
  written.push(write(f('Icons.Dark'), iconDictionary(fw, 'dark')));
  if (fw === FRAMEWORKS.winui) written.push(write(f('Controls'), dictionary(fw, 'buttons, used as Style="{StaticResource Vs.Button.Primary}"', winuiControls())));
}

// Keep NuGet package versions pinned to the design system version.
written.push(
  write(
    'Directory.Build.props',
    `<!-- Generated by scripts/xaml/generate.mjs. The version follows package.json. -->\n<Project>\n  <PropertyGroup>\n    <Version>${pkg.version}</Version>\n    <Authors>Vaporsoft</Authors>\n    <PackageLicenseExpression>${pkg.license.replace(/^\(|\)$/g, '')}</PackageLicenseExpression>\n    <PackageProjectUrl>${pkg.homepage}</PackageProjectUrl>\n    <RepositoryUrl>${pkg.repository.url.replace(/^git\+/, '').replace(/\.git$/, '')}</RepositoryUrl>\n  </PropertyGroup>\n</Project>\n`,
  ),
);

console.log(`xaml: ${written.length} files, ${glyphs.length} glyphs, ${colourIcons.length} colour icons per theme, ${controls.summary}`);
