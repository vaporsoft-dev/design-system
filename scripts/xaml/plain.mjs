// Turns the class styles of the main controls into Avalonia control themes, so
// a plain <Button Content="Save"/> looks right and Classes="primary" reads
// like what it does. The short names of the web (btn p sm) keep working.

// Web class -> name a person would guess.
export const VARIANTS = { p: 'primary', g: 'ghost', d: 'danger', dq: 'danger-quiet', ink: 'ink', ol: 'outline', sm: 'small', lg: 'large', ic: 'icon' };

// A text box that takes lines looks like an area without the class.
const AREA = (rest) => (rest.startsWith('.area') ? `^${rest}, ^[AcceptsReturn=True]${rest.slice(5)}` : `^${rest}`);

// The class styles that become the theme of a control. extra: other controls with the same look.
const PLAIN = [
  { from: ':is(Button).btn', key: 'Vs.btn', type: 'Button', extra: ['ToggleButton', 'RepeatButton', 'DropDownButton'] },
  { from: 'CheckBox.cbx', key: 'Vs.cbx', type: 'CheckBox' },
  { from: 'RadioButton.rdo', key: 'Vs.rdo', type: 'RadioButton' },
  { from: 'CheckBox.swi', key: 'Vs.swi', type: 'ToggleButton', extra: ['ToggleSwitch'], own: false },
  { from: 'TextBox.iw', key: 'Vs.iw', type: 'TextBox' },
  { from: 'ComboBox.sel ComboBoxItem', key: 'Vs.sel.item', type: 'ComboBoxItem' },
  { from: 'ComboBox.sel', key: 'Vs.sel', type: 'ComboBox' },
  { from: 'Slider.sld', key: 'Vs.sld', type: 'Slider' },
];

const BLOCK = /^ {2}<Style Selector="([^"]*)">(?:\n([\s\S]*?)^ {2}<\/Style>|(.*)<\/Style>)\n?/gm;
const tail = (selector, from) => (selector === from ? '' : selector.startsWith(from) && /^[.:\s[]/.test(selector.slice(from.length)) ? selector.slice(from.length) : null);

// ".p.sm:pointerover" also as ".primary.small:pointerover".
function longNames(rest) {
  const long = rest.replace(/^((?:\.[a-z-]+)*)/, (cls) => cls.replace(/\.([a-z-]+)/g, (m, c) => `.${VARIANTS[c] || c}`));
  const names = long === rest ? [rest] : [rest, long];
  // A button with only an icon is square without being told.
  if (rest.includes('.ic')) names.push(rest.replace('.ic', ':icon-only'), long.replace('.icon', ':icon-only'));
  return [...new Set(names)].map((n) => `^${n}`).join(', ');
}

/** styles: the class styles as text -> { themes, styles } */
export function plainThemes(styles) {
  const themes = [];
  const markers = [];
  for (const { from, key, type, extra = [], own = true } of PLAIN) {
    const setters = [];
    const nested = [];
    let found = 0;
    styles = styles.replace(BLOCK, (all, selector, body, line) => {
      const parts = selector.split(', ').map((s) => tail(s, from));
      if (parts.some((p) => p === null) || (parts[0].startsWith(' ') && !parts[0].startsWith(' /template/'))) return all;
      found++;
      const inner = body ? body.replace(/^ {2}/gm, '    ') : `      ${line}\n`;
      if (parts.length === 1 && parts[0] === '') setters.push(inner);
      else nested.push(`      <Style Selector="${parts.map(from === ':is(Button).btn' ? longNames : AREA).join(', ')}">\n${inner.replace(/^ {2}/gm, '    ')}      </Style>\n`);
      return '';
    });
    if (!found) throw new Error(`plain.mjs: no styles for ${from}`);
    const based = from === ':is(Button).btn' ? ' BasedOn="{StaticResource Vs.Box}"' : '';
    themes.push(`    <ControlTheme x:Key="${key}" TargetType="${type}"${based}>\n${setters.join('')}${nested.join('')}    </ControlTheme>\n`);
    for (const t of own ? [type, ...extra] : extra) themes.push(`    <ControlTheme x:Key="{x:Type ${t}}" TargetType="${t}" BasedOn="{StaticResource ${key}}"/>\n`);
    if (!from.includes(' ')) markers.push(`  <Style Selector="${from}"><Setter Property="Theme" Value="{StaticResource ${key}}"/></Style>\n`);
  }
  return { themes: themes.join(''), styles: markers.join('') + styles };
}

const WPF_NAMES = { 'Vs.cbx': ['CheckBox', 'CheckBox'], 'Vs.rdo': ['RadioButton', 'RadioButton'], 'Vs.swi': ['Switch', 'CheckBox'], 'Vs.iw': ['TextBox', 'TextBox'], 'Vs.iw.area': ['TextArea', 'TextBox'], 'Vs.sel': ['ComboBox', 'ComboBox'], 'Vs.sel.item': ['ComboBoxItem', 'ComboBoxItem'], 'Vs.sld': ['Slider', 'Slider'] };
const pascal = (name) => name.replace(/(^|-)(.)/g, (m, dash, c) => c.toUpperCase());

/** The keys of the WPF styles -> styles for plain controls, and readable names such as Vs.Button.Primary. */
export function wpfPlain(keys) {
  const out = [];
  const plain = (type, key) => out.push(`  <Style TargetType="${type}" BasedOn="{StaticResource ${key}}"/>`);
  for (const key of keys) {
    const [, , ...variants] = key.split('.');
    const [name, type] = WPF_NAMES[key] || (/^Vs\.btn(\.|$)/.test(key) ? [['Button', ...variants.map((v) => pascal(VARIANTS[v] || v))].join('.'), 'ButtonBase'] : []);
    if (!name) continue;
    out.push(`  <Style x:Key="Vs.${name}" TargetType="${type}" BasedOn="{StaticResource ${key}}"/>`);
    if (type === 'ButtonBase' ? name === 'Button' : name === type) (type === 'ButtonBase' ? ['Button', 'ToggleButton', 'RepeatButton'] : [type]).forEach((t) => plain(t, key));
  }
  return `  <!-- Controls without a style of their own, and readable names for the styles. -->\n${out.join('\n')}\n`;
}
