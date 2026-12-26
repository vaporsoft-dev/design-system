// The controls have the same names and properties in Avalonia, WPF and WinUI 3. What stands around them differs a
// little: this turns the Avalonia examples of kit.mjs into the XAML of the other two.
import { VARIANTS } from './plain.mjs';

const pascal = (name) => name.replace(/(^|-)(.)/g, (m, dash, c) => c.toUpperCase());
const SIZES = ['small', 'large', 'icon'];
const VARIANT_NAMES = Object.values(VARIANTS).filter((v) => !SIZES.includes(v));

// Classes="primary small" -> Vs.Button.Primary.Small
function buttonStyle(classes) {
  const names = classes.split(' ');
  const parts = [...names.filter((n) => VARIANT_NAMES.includes(n)), ...SIZES.filter((s) => names.includes(s))];
  return `Style="{StaticResource Vs.Button.${parts.map(pascal).join('.')}}"`;
}

// The text of a field reaches the app when the focus leaves it, unless its binding says otherwise. A search is for now.
const SEARCH = /(<vs:SearchField[^>]*? Text="\{Binding \w+[^}]*)\}/g;

// ColumnDefinitions="*,Auto" -> <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
const gridColumns = (sizes) => `<Grid.ColumnDefinitions>${sizes.split(',').map((s) => (s === '*' ? '<ColumnDefinition/>' : `<ColumnDefinition Width="${s}"/>`)).join('')}</Grid.ColumnDefinitions>`;

const common = (xaml) => xaml
  .replace('xmlns="https://github.com/avaloniaui"', 'xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"')
  .replace(/<(\w*Button)([^>]*?) Classes="([^"]*)"/g, (m, tag, rest, classes) => `<${tag}${rest} ${buttonStyle(classes)}`)
  .replace(/<TextBlock([^>]*?) Classes="(\w+)"/g, (m, rest, name) => `<TextBlock${rest} Style="{StaticResource Vs.Text.${pascal(name)}}"`)
  .replace(/<Grid([^>]*?) ColumnDefinitions="([^"]*)"([^>]*)>/g, (m, before, sizes, after) => `<Grid${before}${after}>${gridColumns(sizes)}`);

const DIALECTS = {
  avalonia: (xaml) => xaml,
  wpf: (xaml) => common(xaml)
    .replace(/<ToggleSwitch/g, '<CheckBox Style="{StaticResource Vs.Switch}"')
    .replace(/ PlaceholderText=/g, ' vs:Vs.Placeholder=')
    .replace(SEARCH, '$1, UpdateSourceTrigger=PropertyChanged}')
    .replace(/ ToolTip\.Tip=/g, ' ToolTip=')
    .replace(/<(\/?)MenuFlyout>/g, '<$1ContextMenu>'),
  winui: (xaml) => common(xaml)
    .replace('xmlns:vs="urn:vaporsoft"', 'xmlns:vs="using:Vaporsoft"')
    .replace(/(<ToggleSwitch[^>]*?) IsChecked=/g, '$1 IsOn=')
    // The buttons of WinUI know no Enter and Esc, and it has no GridSplitter.
    .replace(/ (IsCancel|IsDefault)=/g, ' vs:Dialog.$1=')
    .replace(/<GridSplitter/g, '<vs:GridSplitter')
    .replace(/<MenuItem Header=/g, '<MenuFlyoutItem Text=')
    .replace(/ ToolTip\.Tip=/g, ' ToolTipService.ToolTip=')
    // A binding goes one way unless it says otherwise.
    .replace(/ (Text|IsOn|SelectedItem|Choice|Zoom|Start|End|PixelWidth|PixelHeight|Color)="\{Binding (\w+)\}"/g, ' $1="{Binding $2, Mode=TwoWay}"')
    .replace(/(<vs:(?:UnitField|ShortcutRecorder|PathField|DateField|MonthCalendar|CommandPalette|TagChip|Banner|Terminal|DiffView)\b[^>]*? (?:Value|Shortcut|Path|Date|End|IsOn|IsOpen|Query|IsPaused|IsSplit)="\{Binding \w+)\}"/g, '$1, Mode=TwoWay}"')
    .replace(SEARCH, '$1, UpdateSourceTrigger=PropertyChanged}')
    // A window has no size of its own; it is set in code.
    .replace(/(<vs:AppWindow[^>]*?) Width="\d+" Height="\d+"/, '$1'),
};

/** An Avalonia example in the XAML of another platform: avalonia, wpf or winui. */
export const dialect = (platform, xaml) => DIALECTS[platform](xaml);
