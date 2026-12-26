// Writes the properties of the controls, with XML docs, from kit.mjs: Kit.g.cs for Avalonia, WPF and WinUI 3.
// Behaviour is in the .cs files beside it and in windows/, looks in Vaporsoft.Kit.axaml or .xaml.
import { dialect } from './dialect.mjs';
import { CONTROLS, ENUMS } from './kit.mjs';

const TYPES = {
  string: 'string?', object: 'object?', bool: 'bool', double: 'double', int: 'int', brush: 'IBrush?', list: 'IEnumerable?',
  slot: 'object?', numbers: 'IEnumerable<double>?', Column: 'Column?', GridLength: 'GridLength', template: 'IDataTemplate?', bitmap: 'Bitmap?', vector: 'Vector', color: 'Color', flyout: 'FlyoutBase?', decimal: 'decimal', picture: 'IImage?', command: 'ICommand?', date: 'DateTime?', CommandPalette: 'CommandPalette?',
};
const esc = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

export const enumOf = (values) => {
  const found = ENUMS[values.join(',')];
  if (!found) throw new Error(`kit.mjs: no enum for ${values.join(', ')}`);
  return found[0];
};
export const typeName = (type) => (Array.isArray(type) ? enumOf(type) : type);

function literal(type, value) {
  if (value === null || value === false) return '';
  if (Array.isArray(type)) return value === type[0] ? '' : `${enumOf(type)}.${value}`;
  if (value === 'NaN') return 'double.NaN';
  if (type === 'decimal') return `${value}m`;
  if (type === 'color') return `Color.FromUInt32(0xFF${value.slice(1)})`;
  if (type === 'GridLength') return 'new GridLength(1, GridUnitType.Star)';
  if (type === 'string') return JSON.stringify(value);
  return value === 0 ? '' : String(value);
}

function property(owner, name, [type, value, text, mode, coerce], holds) {
  if (type === 'binding' || type === 'template') {
    // A path into an item: kept as a binding, and compiled against the type of ItemsSource.
    const items = owner === 'Column' ? 'nameof(Table.ItemsSource), AncestorType = typeof(Table)' : 'nameof(ItemsSource)';
    const [attr, cs] = type === 'binding' ? ['AssignBinding, ', 'BindingBase?'] : ['', TYPES.template];
    return `    /// <summary>${esc(text)}</summary>\n    [${attr}InheritDataTypeFromItems(${items})]\n    public ${cs} ${name} { get; set; }\n`;
  }
  // One or more controls, written one after the other in XAML.
  if (type === 'controls') return `    /// <summary>Defines the <see cref="${name}"/> property.</summary>\n` +
    `    public static readonly DirectProperty<${owner}, Controls> ${name}Property = AvaloniaProperty.RegisterDirect<${owner}, Controls>(nameof(${name}), o => o.${name});\n` +
    `    /// <summary>${esc(text)}</summary>\n${holds === name ? '    [Content]\n' : ''}` +
    `    public Controls ${name} { get; } = [];\n`;
  const cs = Array.isArray(type) ? enumOf(type) : TYPES[type];
  if (!cs) throw new Error(`kit.mjs: ${owner}.${name} has the unknown type ${type}`);
  const args = [`nameof(${name})`];
  if (literal(type, value)) args.push(literal(type, value));
  if (mode) args.push(`defaultBindingMode: BindingMode.${mode}`);
  if (coerce) args.push(`coerce: ${coerce}`);
  return `    /// <summary>Defines the <see cref="${name}"/> property.</summary>\n` +
    `    public static readonly StyledProperty<${cs}> ${name}Property = AvaloniaProperty.Register<${owner}, ${cs}>(${args.join(', ')});\n` +
    `    /// <summary>${esc(text)}</summary>\n${holds === name ? '    [Content]\n' : ''}` +
    `    public ${cs} ${name} { get => GetValue(${name}Property); set => SetValue(${name}Property, value); }\n`;
}

// The behaviour of these is written once for all platforms, in shared/. Each platform calls the same two methods there:
// Made for a new one, and Set when one of its own properties has changed. One that derives from Drawn also draws again.
const isDrawn = (c) => c.drawn || c.base === 'Drawn';
const drawn = (name, c) => `    /// <summary>Makes one with every property at its default.</summary>
    public ${name}() => Made();
    partial void Made();
    partial void Set(AvaloniaProperty property);
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property.OwnerType != typeof(${name})) return;
        Set(change.Property);${c.base === 'Drawn' ? '\n        Refresh();' : ''}
    }

`;

const docs = (platform, c) => [
  `/// <summary>${esc(c.summary)}</summary>`,
  `/// <remarks><para>Use: ${esc(c.use)}</para><para>Not: ${esc(c.not)}</para>${c.content ? `<para>Content: ${esc(c.content)}</para>` : ''}</remarks>`,
  `/// <example><code>\n${esc(dialect(platform, c.example)).split('\n').map((l) => `/// ${l}`).join('\n')}\n/// </code></example>`,
];

function control(name, c) {
  const doc = docs('avalonia', c);
  const props = Object.entries(c.props || {}).map(([p, def]) => property(name, p, def, c.holds));
  // A drawn control has its look from Drawn, a panel has none.
  const key = c.base === 'Drawn' || (c.drawn && isPanel(c.base)) ? '' : `    /// <summary>A class of your own that derives from this one keeps its look.</summary>\n    protected override Type StyleKeyOverride => typeof(${c.as || name});\n\n`;
  return `${doc.join('\n')}\npublic partial class ${name} : ${c.base}\n{\n${key}${isDrawn(c) ? drawn(name, c) : ''}${props.join('\n')}}\n`;
}

// ---------- WPF and WinUI 3: dependency properties ----------
// Written by hand there: Icon beside the theme, the file controls in Files.cs.
const BY_HAND = { wpf: ['Icon', 'FileDrop', 'FilePicker'], winui: ['Icon', 'FileDrop', 'FilePicker', 'AppWindow'] };
// A panel has no template, and so no style of its own to find.
const isPanel = (base) => base === 'Panel' || CONTROLS[base]?.base === 'Panel';
const PLATFORMS = {
  wpf: {
    using: ['System', 'System.Collections', 'System.Collections.Generic', 'System.Windows.Input', 'System.Windows', 'System.Windows.Controls', 'System.Windows.Data', 'System.Windows.Media', 'System.Windows.Media.Imaging'],
    types: { bitmap: 'BitmapSource?', flyout: 'ContextMenu?' },
    // ThemeChoice stands beside the theme.
    enums: (name) => name !== 'ThemeChoice',
    bases: { TemplatedControl: 'Control', Control: 'FrameworkElement', StyledElement: 'FrameworkContentElement' },
    binding: 'BindingBase?',
    meta: (value, flags, changed) => `new FrameworkPropertyMetadata(${[value, flags, changed].filter(Boolean).join(', ')})`,
    // What the bar of a window holds can be a child of the window already.
    controls: 'new(o => { if (Kit.IsFree(o)) AddLogicalChild(o); }, o => { if (Kit.IsOf(o, this)) RemoveLogicalChild(o); })',
    flags: (base, mode) => [mode === 'TwoWay' && 'FrameworkPropertyMetadataOptions.BindsTwoWayByDefault', base === 'Control' && 'FrameworkPropertyMetadataOptions.AffectsRender'].filter(Boolean).join(' | '),
    made: (name, base, as = name) => (['StyledElement', 'Window', 'Drawn'].includes(base) || isPanel(base) ? '' : `    static ${name}() => DefaultStyleKeyProperty.OverrideMetadata(typeof(${name}), new FrameworkPropertyMetadata(typeof(${as})));\n\n`) +
      `    /// <summary>Makes one with every property at its default.</summary>\n    public ${name}() => Made();\n\n`,
  },
  winui: {
    using: ['System', 'System.Collections', 'System.Collections.Generic', 'System.Windows.Input', 'Microsoft.UI.Xaml', 'Microsoft.UI.Xaml.Controls', 'Microsoft.UI.Xaml.Controls.Primitives', 'Microsoft.UI.Xaml.Data', 'Microsoft.UI.Xaml.Media', 'Microsoft.UI.Xaml.Media.Imaging', 'Windows.Foundation', 'Windows.UI'],
    // Its XAML can't write a decimal, and it has no Vector.
    types: { bitmap: 'WriteableBitmap?', vector: 'Point', decimal: 'double' },
    enums: () => true,
    bases: { TemplatedControl: 'Control', StyledElement: 'FrameworkElement', Column: 'DependencyObject', Gallery: 'GridView', ListBox: 'ListView', ListBoxItem: 'ListViewItem' },
    binding: 'Binding?',
    meta: (value, flags, changed) => `new PropertyMetadata(${value}, ${changed})`,
    controls: '[]',
    flags: () => '',
    made: (name, base, as = name) => `    /// <summary>Makes one with every property at its default.</summary>\n    public ${name}()\n    {\n` +
      (['StyledElement', 'Drawn'].includes(base) || isPanel(base) ? '' : `        DefaultStyleKey = typeof(${as});\n`) + '        Made();\n    }\n\n',
  },
};
const WINDOWS_TYPES = { ...TYPES, brush: 'Brush?', template: 'DataTemplate?', slot: 'object?', picture: 'ImageSource?' };

function windowsDefault(type, value, cs) {
  if (type === 'decimal') return cs === 'double' ? `${value}.0` : `${value}m`;
  if (type === 'color') return `Color.FromArgb(255, ${value.slice(1).match(/../g).map((c) => `0x${c}`).join(', ')})`;
  if (type === 'vector') return `default(${cs})`;
  if (value === 'NaN') return 'double.NaN';
  if (Array.isArray(type)) return `${enumOf(type)}.${value}`;
  if (type === 'GridLength') return 'new GridLength(1, GridUnitType.Star)';
  if (type === 'string' && value !== null) return JSON.stringify(value);
  if (type === 'double') return Number.isInteger(value) ? `${value}.0` : String(value);
  return value === null ? 'null' : String(value);
}

function windowsProperty(platform, owner, base, name, [type, value, text, mode]) {
  const p = PLATFORMS[platform];
  const doc = `    /// <summary>${esc(text)}</summary>\n`;
  if (type === 'binding') return `${doc}    public ${p.binding} ${name} { get; set; }\n`;
  if (type === 'template') return `${doc}    public DataTemplate? ${name} { get; set; }\n`;
  if (type === 'controls') return `${doc}    public ControlList ${name} => field ??= ${p.controls};\n`;
  const cs = Array.isArray(type) ? enumOf(type) : p.types[type] ?? WINDOWS_TYPES[type];
  if (!cs) throw new Error(`kit.mjs: ${owner}.${name} has the unknown type ${type}`);
  return `    /// <summary>Defines the <see cref="${name}"/> property.</summary>\n` +
    `    public static readonly DependencyProperty ${name}Property = DependencyProperty.Register(\n` +
    `        nameof(${name}), typeof(${type !== 'date' ? cs.replace('?', '') : platform === 'wpf' ? cs : 'object'}), typeof(${owner}), ${p.meta(windowsDefault(type, value, cs), p.flags(base, mode), platform === 'wpf' && type === 'slot' ? 'OnSlotChanged' : 'OnChanged')});\n` +
    `${doc}    public ${cs} ${name} { get => (${cs})GetValue(${name}Property); set => SetValue(${name}Property, value); }\n`;
}

// WPF: what a property holds belongs to the control, so names, resources and the data context reach it.
function logical(name, c) {
  const of = (...types) => Object.entries(c.props || {}).filter(([, [type]]) => types.includes(type)).map(([k]) => k);
  if (!of('slot', 'controls').length) return '';
  return (of('slot').length ? '    static void OnSlotChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)\n    {\n' +
    `        var owner = (${name})o;\n` +
    '        if (e.OldValue is DependencyObject old && LogicalTreeHelper.GetParent(old) == owner) owner.RemoveLogicalChild(old);\n' +
    '        if (e.NewValue is DependencyObject now && LogicalTreeHelper.GetParent(now) == null) owner.AddLogicalChild(now);\n' +
    `        ${isDrawn(c) ? 'OnChanged(o, e)' : 'owner.Changed(e)'};\n    }\n` : '') +
    `    /// <inheritdoc/>\n    protected override IEnumerator LogicalChildren => Kit.Children(this, base.LogicalChildren, [${[...of('slot'), ...of('controls').map((k) => `.. ${k}`)].join(', ')}]);\n\n`;
}

function windowsControl(platform, name, c) {
  const p = PLATFORMS[platform];
  const props = Object.entries(c.props || {}).map(([k, def]) => windowsProperty(platform, name, c.base, k, def));
  const holds = !c.holds ? '' : platform === 'wpf' ? `[System.Windows.Markup.ContentProperty(nameof(${c.holds}))]\n` : `[Microsoft.UI.Xaml.Markup.ContentProperty(Name = nameof(${c.holds}))]\n`;
  return `${docs(platform, c).join('\n')}\n${holds}public partial class ${name} : ${p.bases[name] || p.bases[c.base] || c.base}\n{\n${p.made(name, c.base, c.as)}` +
    `    partial void Made();\n    partial void ${isDrawn(c) ? 'Set(DependencyProperty property)' : 'Changed(DependencyPropertyChangedEventArgs e)'};\n` +
    `    static void OnChanged(DependencyObject o, DependencyPropertyChangedEventArgs e) ${!isDrawn(c) ? `=> ((${name})o).Changed(e);` : c.base === 'Drawn' ? `{ var owner = (${name})o; owner.Set(e.Property); owner.Refresh(); }` : `=> ((${name})o).Set(e.Property);`}\n${platform === 'wpf' ? logical(name, c) : ''}\n${props.join('\n')}}\n`;
}

function windowsCode(platform) {
  const p = PLATFORMS[platform];
  const controls = Object.entries(CONTROLS).filter(([n]) => !BY_HAND[platform].includes(n));
  return `// Generated by scripts/xaml/kit-code.mjs from scripts/xaml/kit.mjs. Do not edit.
#nullable enable
${p.using.map((u) => `using ${u};`).join('\n')}

namespace Vaporsoft;

${[...enumCode(p.enums), ...controls.map(([n, c]) => windowsControl(platform, n, c))].join('\n')}`;
}

// members without texts are written by hand elsewhere.
const enumCode = (wanted = () => true) => Object.entries(ENUMS).filter(([, e]) => e[2] && wanted(e[0])).map(([values, [name, text, members]]) =>
  `/// <summary>${esc(text)}</summary>\npublic enum ${name}\n{\n` +
  values.split(',').map((m, k) => `    /// <summary>${esc(members[k])}</summary>\n    ${m},\n`).join('') + '}\n');

/** [[path below platforms/xaml, text]] */
export function kitCode() {
  const text = `// Generated by scripts/xaml/kit-code.mjs from scripts/xaml/kit.mjs. Do not edit.
#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Metadata;

namespace Vaporsoft;

${[...enumCode(), ...Object.entries(CONTROLS).map(([n, c]) => control(n, c))].join('\n')}`;
  return [['avalonia/Kit.g.cs', text], ['wpf/Kit.g.cs', windowsCode('wpf')], ['winui/Kit.g.cs', windowsCode('winui')]];
}
