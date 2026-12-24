// Builds the control styles and converts every component snippet.
//   platforms/xaml/wpf/Vaporsoft.Controls.xaml          keyed control styles (Vs.btn.p)
//   platforms/xaml/avalonia/Vaporsoft.Controls.axaml    class styles (Classes="btn p")
//   components/<Name>/snippet.wpf.xaml, snippet.avalonia.axaml
//   platforms/xaml/snippets.json                        what converted, and why the rest is web-only

import fs from 'node:fs';
import path from 'node:path';
import { BOX_THEME, FAMILIES, HAND_STYLES, extraFamilies, styleSet } from './controls.mjs';
import { convertSnippet } from './convert.mjs';
import { plainThemes, wpfPlain } from './plain.mjs';
import { styleKey, write as writeXaml } from './writer.mjs';

const PRESENTATION = 'http://schemas.microsoft.com/winfx/2006/xaml/presentation';
const X = 'http://schemas.microsoft.com/winfx/2006/xaml';

// Components that are a control, because they need code. The snippet is the control: on both platforms, or
// only on those named here, and then the others get the converted markup.
const AS_CONTROL = {
  Kbd: { avalonia: '<vs:KeyCaps Text="Ctrl K"/>' },
  SearchField: { avalonia: '<vs:SearchField Shortcut="/"/>' },
  Dialog: { avalonia: `<vs:Dialog Title="Title" Content="Description text.">
  <vs:Dialog.Actions>
    <Button Content="Cancel" IsCancel="True"/>
    <Button Content="Save" Classes="primary" IsDefault="True"/>
  </vs:Dialog.Actions>
</vs:Dialog>` },
  Toolbar: { avalonia: `<vs:Toolbar AutomationProperties.Name="Tools">
  <vs:ToolGroup>
    <ToggleButton vs:Icon.Lead="cursor" ToolTip.Tip="Select" IsChecked="True"/>
    <ToggleButton vs:Icon.Lead="crop" ToolTip.Tip="Crop"/>
  </vs:ToolGroup>
  <vs:ToolGroup>
    <Button Classes="ghost" vs:Icon.Lead="undo" ToolTip.Tip="Undo"/>
  </vs:ToolGroup>
  <vs:ToolGroup AtEnd="True">
    <Button Classes="primary" Content="Save"/>
  </vs:ToolGroup>
</vs:Toolbar>` },
  PixelCanvas: { wpf: '<Image Source="{Binding Picture}" Height="240" Stretch="Uniform" RenderOptions.BitmapScalingMode="NearestNeighbor"/>', avalonia: '<vs:PixelCanvas Height="240" ShowGrid="True" Source="{Binding Picture}"/>' },
  TreeView: { avalonia: '<TreeView><TreeViewItem Header="Folder" vs:Icon.Lead="folder" IsExpanded="True"><TreeViewItem Header="Folder" vs:Icon.Lead="folder"/><TreeViewItem Header="Name" vs:Icon.Lead="file"/></TreeViewItem></TreeView>' },
  SplitPane: { avalonia: '<Grid ColumnDefinitions="*,Auto,1.4*" Height="150"><TextBlock Classes="value" Text="Start" Margin="12"/><GridSplitter Grid.Column="1" AutomationProperties.Name="Width of the first pane"/><TextBlock Grid.Column="2" Classes="value" Text="End" Margin="12"/></Grid>' },
  Gallery: { wpf: '<ListBox SelectedIndex="1" ScrollViewer.HorizontalScrollBarVisibility="Disabled"><ListBox.ItemsPanel><ItemsPanelTemplate><WrapPanel ItemWidth="96" ItemHeight="96"/></ItemsPanelTemplate></ListBox.ItemsPanel><ListBoxItem>Cup</ListBoxItem><ListBoxItem>Leaf</ListBoxItem><ListBoxItem>Moon</ListBoxItem></ListBox>', avalonia: '<vs:Gallery TileWidth="96" TileHeight="96" SelectedIndex="1"><ListBoxItem>Cup</ListBoxItem><ListBoxItem>Leaf</ListBoxItem><ListBoxItem>Moon</ListBoxItem></vs:Gallery>' },
  ViewFrame: { wpf: '<Border Height="280" BorderThickness="1" BorderBrush="{DynamicResource Vs.Brush.LineStrong}" Background="{DynamicResource Vs.Brush.Well}"><Viewport3D/></Border>', avalonia: '<vs:ViewFrame Yaw="30" Pitch="20" Height="280" HorizontalContentAlignment="Center"><vs:Icon Kind="cube" Size="96" VerticalAlignment="Center"/></vs:ViewFrame>' },
  ChoiceCards: { wpf: '<StackPanel><RadioButton GroupName="start" IsChecked="True" Content="Blank"/><RadioButton GroupName="start" Content="From a picture" Margin="0,8,0,0"/></StackPanel>', avalonia: `<vs:ChoiceCards SelectedIndex="0">
  <vs:ChoiceCard Title="Blank" Text="Start with nothing." Icon="file"/>
  <vs:ChoiceCard Title="From a picture" Text="Take its size and its colors." Icon="image"/>
</vs:ChoiceCards>` },
  PackageCard: { avalonia: `<vs:PackageCard Title="cards.zip" Size="4.2 MB" Footer="Pictures stay as they are.">
  <vs:PackagePart Title="cards/" Detail="120"/>
  <vs:PackagePart Title="rarity.csv" Detail="1"/>
  <vs:PackagePart Title="set.json" Detail="1"/>
  <vs:PackagePart Title="cover.png" Detail="1"/>
</vs:PackageCard>` },
  CompareView: { avalonia: `<vs:CompareView BeforeTitle="Monday" AfterTitle="Today">
  <vs:CompareView.Before>
    <vs:DetailSet><vs:Detail Title="Processor" Value="8 cores"/><vs:Detail Title="Memory" Value="16 GB"/></vs:DetailSet>
  </vs:CompareView.Before>
  <vs:CompareView.After>
    <vs:DetailSet><vs:Detail Title="Processor" Value="8 cores"/><vs:Detail Title="Memory" Value="32 GB"/></vs:DetailSet>
  </vs:CompareView.After>
</vs:CompareView>` },
  TipPanel: { avalonia: '<vs:TipPanel Amount="4" Note="Paid with Stripe"/>' },
  LockedContent: { wpf: '<Border BorderThickness="1" BorderBrush="{DynamicResource Vs.Brush.LineStrong}" Padding="24"><StackPanel HorizontalAlignment="Center"><TextBlock Text="For supporters" HorizontalAlignment="Center"/><TextBlock Text="Source files come with the Patron tier." Margin="0,8"/><Button Content="See the tiers" HorizontalAlignment="Center"/></StackPanel></Border>', avalonia: `<vs:LockedContent Title="For supporters" Reason="Source files come with the Patron tier." Action="See the tiers">
  <TextBlock Classes="body" Text="Preview"/>
</vs:LockedContent>` },
  Reorder: { avalonia: '<ListBox vs:Reorder.IsEnabled="True"><ListBoxItem>Background</ListBoxItem><ListBoxItem>Body</ListBoxItem><ListBoxItem>Hat</ListBoxItem></ListBox>' },
  RangeSlider: { avalonia: '<vs:RangeSlider Start="20" End="60"/>' },
  SizeField: { avalonia: '<vs:SizeField PixelWidth="64" PixelHeight="48"/>' },
  ColorPicker: { avalonia: '<vs:ColorPicker Color="#A11F31" CanKeep="True"/>' },
  FileDrop: '<vs:FileDrop Accept="Images: .png .svg; Archives: .zip" MaxSize="50" Hint="PNG, SVG or ZIP, up to 50 MB"/>',
  FilePicker: '<vs:FilePicker Accept="Images: .png .jpg; Documents: .pdf" Multiple="True" Height="480" BorderThickness="1"/>',
};

export function buildControls(repo) {
  const pkg = JSON.parse(fs.readFileSync(path.join(repo, 'package.json'), 'utf8'));
  const head = (what) => `<!-- Vaporsoft design system ${pkg.version}: ${what}.\n     Generated by scripts/xaml/build-controls.mjs from css/vaporsoft.css. Do not edit. -->\n`;
  const report = {};
  const files = [];
  const used = new Set();
  const dir = path.join(repo, 'components');
  for (const name of fs.readdirSync(dir).sort()) {
    const snippet = path.join(dir, name, 'snippet.html');
    if (!fs.existsSync(snippet)) continue;
    const control = typeof AS_CONTROL[name] === 'string' ? { wpf: AS_CONTROL[name], avalonia: AS_CONTROL[name] } : AS_CONTROL[name] || {};
    const asControl = { wpf: control.wpf && `${control.wpf}\n`, avalonia: control.avalonia && `${control.avalonia.replace(/^<[\w:]+/, '$& xmlns:vs="urn:vaporsoft"')}\n` };
    if (asControl.wpf && asControl.avalonia) {
      const wpf = `components/${name}/snippet.wpf.xaml`, avalonia = `components/${name}/snippet.avalonia.axaml`;
      files.push([wpf, asControl.wpf], [avalonia, asControl.avalonia]);
      report[name] = { status: 'converted', wpf, avalonia };
      continue;
    }
    const result = convertSnippet(fs.readFileSync(snippet, 'utf8'), name);
    const wpfFile = `components/${name}/snippet.wpf.xaml`;
    const avFile = `components/${name}/snippet.avalonia.axaml`;
    if (result.status === 'converted') {
      result.uses.forEach((k) => used.add(k));
      files.push([wpfFile, asControl.wpf || writeXaml(result.tree, 'wpf')]);
      files.push([avFile, asControl.avalonia || writeXaml(result.tree, 'avalonia')]);
      report[name] = { status: 'converted', wpf: wpfFile, avalonia: avFile };
    } else {
      for (const f of [wpfFile, avFile]) if (fs.existsSync(path.join(repo, f))) fs.rmSync(path.join(repo, f));
      report[name] = { status: 'web-only', reason: `The snippet ${result.reason}.` };
    }
  }
  // Styles last: converting the snippets registers the button families they use.
  const sets = [...FAMILIES.map(styleSet), ...HAND_STYLES.map((f) => f()), ...extraFamilies()
      .filter((f) => used.has(styleKey([f.name]))) // not those of web-only snippets
      .sort((a, b) => a.name.localeCompare(b.name))
      .map(styleSet),
  ];

  // WPF and WinUI refuse a whole dictionary for one key used twice.
  const keys = sets.flatMap((s) => [...s.wpf.matchAll(/^ {2}<\w+ x:Key="([^"]+)"/gm)].map(([, k]) => k));
  const twice = keys.filter((k, i) => keys.indexOf(k) !== i);
  if (twice.length) throw new Error(`Two WPF control styles share a key: ${twice.join(', ')}`);

  files.push([
    'platforms/xaml/wpf/Vaporsoft.Controls.xaml',
    `${head('styles for plain controls, and their variants, used as Style="{StaticResource Vs.Button.Primary}"')}<ResourceDictionary xmlns="${PRESENTATION}" xmlns:x="${X}" xmlns:vs="clr-namespace:Vaporsoft">\n${sets.map((s) => s.wpf).join('\n')}\n${wpfPlain(keys)}</ResourceDictionary>\n`,
  ]);
  const plain = plainThemes(sets.map((s) => s.avalonia).join('\n') + '\n');
  files.push([
    'platforms/xaml/avalonia/Vaporsoft.Controls.axaml',
    `${head('buttons, fields, checks, switches, selects and sliders. Variants are classes: Classes="primary small"')}<Styles xmlns="https://github.com/avaloniaui" xmlns:x="${X}" xmlns:vs="using:Vaporsoft">\n  <Styles.Resources>\n${BOX_THEME()}${plain.themes}  </Styles.Resources>\n${plain.styles}</Styles>\n`,
  ]);

  files.push(['platforms/xaml/snippets.json', JSON.stringify(report, null, 1) + '\n']);

  // The component index (written by generate-stories.mjs) lists the XAML
  // versions too, so agents find them next to the HTML snippet.
  const indexFile = path.join(repo, 'components/index.json');
  if (fs.existsSync(indexFile)) {
    const index = JSON.parse(fs.readFileSync(indexFile, 'utf8'));
    for (const c of index.components) {
      if (report[c.name]) c.xaml = report[c.name];
      else delete c.xaml;
    }
    files.push(['components/index.json', JSON.stringify(index, null, 1) + '\n']);
  }
  const converted = Object.values(report).filter((r) => r.status === 'converted').length;
  return {
    files,
    summary: `${converted} of ${Object.keys(report).length} snippets converted`,
  };
}
