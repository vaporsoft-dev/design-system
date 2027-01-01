# Vaporsoft design system {{version}}

> Clean-room look for apps and sites: white or ink grounds, 1 px lines, square corners, mono labels and one carmine accent. Light and dark. Packages for Avalonia, WPF, WinUI 3 and the web.

This file is enough to choose a component. For its properties, allowed values and an example, look it up in `agent/index.json`: one component per line, so `grep '"name":"Table"' agent/index.json` gives all there is to know. Whole screens to start from are in `agent/recipes`, in a folder for each platform: settings, a list with details, a dashboard, sign-in, and the empty, loading and error states. Start from the closest one; it already looks right.

Where the files are:

- npm: `node_modules/@vaporsoft-dev/design-system/agent/`
- NuGet: `~/.nuget/packages/vaporsoft.designsystem.avalonia/{{version}}/agent/` (or `vaporsoft.designsystem.wpf`, `vaporsoft.designsystem.winui`)
- Web: https://www.vaporsoft.dev/design-system/agent/index.json

## Rules

1. Use a component before you draw one. Never set a font, a font size, a colour or a corner by hand: every one has a name.
2. One primary button per view. Carmine marks one thing, never decoration.
3. Sentence case in the source. Labels and buttons become capitals by themselves.
4. A colour never stands alone: put a word beside it.
5. An icon that is a button needs a tooltip or an accessible name.
6. Every list needs an empty state, every error says what to do next.
7. No rounded pills, shadows on panels, gradients, or orange, yellow, green and blue as decoration.
8. A button beside a text field has its height and stands level with it. Put both in one row, and when the field has a label above it, align the button to the bottom.
9. Space in steps of 4: 8 inside a group, 16 between rows of controls, 24 to 32 between sections.

## Avalonia

Avalonia 12.2 or later in 12, .NET 10. Works with trimming and native AOT.

```sh
dotnet add package Vaporsoft.DesignSystem.Avalonia --version {{version}}
```

`App.axaml` needs one line and nothing else, no FluentTheme:

```xml
<Application xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vs="urn:vaporsoft" x:Class="Sample.App" RequestedThemeVariant="Default">
  <Application.Styles>
    <vs:VaporsoftTheme/>
  </Application.Styles>
</Application>
```

The main window is a `vs:AppWindow`, and every screen is a `vs:AppPage`. Their classes derive from `AppWindow` and `AppPage`:

```xml
<vs:AppWindow xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
              xmlns:vs="urn:vaporsoft" xmlns:app="using:Sample" x:Class="Sample.MainWindow" x:DataType="app:MainWindow"
              Title="Sample" Mark="彩" Width="1100" Height="720" MinWidth="960" MinHeight="560">
  <vs:AppWindow.Sidebar>
    <vs:Sidebar ItemsSource="{Binding Pages}" SelectedIndex="0" Name="Navigation"
                IconBinding="{Binding Icon}" TitleBinding="{Binding Title}"/>
  </vs:AppWindow.Sidebar>
  <ContentControl Content="{Binding #Navigation.((app:Page)SelectedItem)?.View}"/>
</vs:AppWindow>
```

```csharp
public sealed record Page(string Title, string Icon, Control View);

public partial class MainWindow : AppWindow
{
    public IReadOnlyList<Page> Pages { get; } = [new("Settings", "settings", new SettingsPage())];
    public MainWindow() { DataContext = this; InitializeComponent(); }
}
```

```xml
<vs:AppPage xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
            xmlns:vs="urn:vaporsoft" x:Class="Sample.SettingsPage" Title="Settings">
  <vs:Section Number="01" Title="General">
    <vs:SettingsRow Title="Theme" Help="System follows the computer."><vs:ThemeSwitch/></vs:SettingsRow>
    <vs:SettingsRow Title="Start with the computer"><ToggleSwitch/></vs:SettingsRow>
  </vs:Section>
</vs:AppPage>
```

- An `AppPage` scrolls and has its margins. Put sections straight into it, no ScrollViewer and no Margin. Set `Fill="True"` when the last thing on the page, such as a `Table`, scrolls by itself.
- Plain controls (`Button`, `TextBox`, `CheckBox`, …) already have the look. Variants are classes: `Classes="primary small"`.
- Text gets its style and colour from classes: `<TextBlock Classes="note" Text="…"/>`, `Classes="value ok"`.
- Colours, when you draw something yourself: `{DynamicResource Vs.Brush.Ink}`. The names: {{brushes}}.
- Lists take `ItemsSource` and name the parts of an item with `…Binding` properties. No templates needed.
- Set `x:DataType` on the window or page for compiled bindings.
- A web component without a control here is in `agent/snippets/<Name>.axaml`, ready to paste.
- `Toast.Show(this, "Saved")` shows a message from any control. With a way back: `Toast.Show(this, "3 files deleted", action: "Undo", act: Restore)`.
- Every command of the app, searched by typing: put a `<vs:CommandPalette>` with a `<vs:CommandItem Group="Actions" Title="Export" Command="…"/>` for each into the `Palette` of the `vs:CommandField`. The field and its shortcut open it. `ItemsSource` adds commands from code.
- A day, a time or both: `<vs:DateField Date="…" Shows="DateAndTime"/>`, never DatePicker or CalendarDatePicker. Two days: `IsRange="True"` with `Date` and `End`. A month that stays in view: `<vs:MonthCalendar/>`.
- One of ten choices or more, or several: `<vs:SearchSelect ItemsSource="…" TitleBinding="{Binding Name}" SelectedItem="…"/>`, with `Multiple="True"` and `SelectedItems` for several. A few choices stay `vs:Segments` or a ComboBox.
- Several rows of a table: `Multiple="True"`, then read `SelectedItems`. People drag the edge of a header to change its width; `CanResize="False"` on a `vs:Column` keeps it.
- States and topics: `<vs:Badge Text="Live" Kind="Ok"/>`, `<vs:TagChip Text="rain"/>`, `<vs:Avatar Person="Mika Sato"/>`. A note in a text: `<vs:Callout Title="Note">`, across the page: `<vs:Banner/>`, below a field: `<vs:InlineMessage/>`.
- How far a job is: `<vs:Steps Current="1">` with a `<vs:Step Title="…"/>` for each. What happened: `<vs:Timeline>`. While something loads: `<vs:Skeleton Lines="3"/>` in the place of a text, `<vs:Loader Text="Reading"/>` for the rest.
- Fields of a kind: `<vs:UnitField Value="…" Unit="px"/>` for a number, `<vs:PathField Path="…"/>` for a file or folder, `<vs:ShortcutRecorder Shortcut="…"/>` to record keys.
- Something hard to undo, without a dialog: `<vs:ConfirmButton Text="Delete" Question="Delete 3 files?"/>` asks in its place, `<vs:HoldButton Text="Delete"/>` wants to be held.
- Code: `<vs:CodeWindow Syntax="csharp" Text="…"/>`. A log: `<vs:Terminal/>` and `terminal.Write("Saved", TerminalLevel.Ok)` from any thread. Two versions of a text: `<vs:DiffView Before="…" After="…"/>`. JSON: `<vs:DataInspector Json="…"/>`.
- A panel from the right: a `<vs:Drawer>`, shown like a Dialog. More about a name or a picture: `<vs:HoverCard>` around it, with the card in `HoverCard.Card`. One page in the place of another: `<vs:PageHost Content="{Binding Page}"/>`.
- Dialogs, messages, menus, lists and pages move in by themselves. `Motion.IsReduced = true` stops all of it; on Windows it starts as the setting of the computer.
- The title bar: `Look` picks one of the seven windows (`Lines`, `Bench`, `Tray`, `Chamber`, `Rack`, `Section`, `Slide`; leave it out to follow the computer). Give it a `Subtitle` (the page or document), a `Note` (a sentence about it) and a `Mark` (the kanji of the app). Its parts go in `<vs:AppWindow.Tools>` in any order, and each window has its own place and form for them. The two to six main pages are a `vs:ViewSwitcher`, not a Sidebar. The others: `vs:AppMenu`, `vs:HistoryKeys`, `vs:PathBar`, `vs:ChromeTabs`, `vs:CommandField`, `vs:LockSwitch`, `vs:WindowList`, `vs:LoomProgress`, `vs:AlertKey`, `vs:AccountKey`, `vs:DocumentId`, or a `vs:ChromeKey` of your own. `ShowPin`, `ShowSnap`, `ShowFullScreen`, `ShowCollapse` and `ShowPanelKey` add keys. Below 560 px it takes its small form, and what does not fit moves under a More key by itself.
- Tools for the content below: `<vs:Toolbar>` with a `<vs:ToolGroup>` for each kind of tool. Groups wrap whole; `Stretch` fills the line, `AtEnd` goes to its far end.
- A small picture to draw on or look at closely: `<vs:PixelCanvas Source="{Binding Picture}" StrokeStarted="…" StrokeMoved="…"/>`. Draw into your bitmap and call `Refresh()`. See the recipe `EditorPage`.
- Many pictures: `<vs:Gallery ItemsSource="…" TileWidth="120" TileHeight="144">` with an `ItemTemplate`, never a WrapPanel in a ScrollViewer.
- A 3D model: `<vs:ViewFrame Yaw="…" Pitch="…" ViewChanged="…">` around the control that draws it.
- A few choices that need a sentence: `<vs:ChoiceCards>`. What an export holds: `<vs:PackageCard>`.
- Before and after: `<vs:CompareView Before="…" After="…"/>`. A tip: `<vs:TipPanel/>`. What comes with a tier: `<vs:LockedContent>`.
- An order that people change: `vs:Reorder.IsEnabled="True" vs:Reorder.Moved="Move"` on a ListBox, a TreeView or a Table, and `list.Move(e.From, e.To)` in the method.
- The menu of a table row: `<vs:Table.RowMenu><MenuFlyout>…` with bindings to the item of the row.
- From and to on one track: `<vs:RangeSlider Start="…" End="…"/>`. A picture size: `<vs:SizeField PixelWidth="…" PixelHeight="…"/>`. Any color: `<vs:ColorPicker Color="…"/>`.
- `if (await Dialog.ConfirmAsync(this, "Delete 3 exports?", "You can’t undo this.", "Delete 3 files", danger: true))` asks for a yes. For a form: `await Dialog.ShowAsync<string>(this, dialog)`, which waits until `dialog.Close(name)`. A button with `IsCancel` closes by itself.
- `await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg" })` asks for files and gives their paths. `Mode` also saves or chooses a folder.
- An icon of your own: `Icons.Add("dice", "M4 4h16v16h-16Z")` when the app starts, then `Kind="dice"` like any other.
- High contrast follows the computer. To offer it as a setting, set `HighContrast` on the theme.
- The package carries its fonts. To leave them out, set `<VaporsoftFonts>Latin</VaporsoftFonts>` (no Japanese) or `None` in the project file.

Which control:

{{avalonia}}

## WPF

.NET 10 on Windows. The controls are those of the Avalonia list above, with the same names and properties.

```sh
dotnet add package Vaporsoft.DesignSystem.Wpf --version {{version}}
```

```xml
<Application x:Class="Sample.App" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:vs="urn:vaporsoft" StartupUri="MainWindow.xaml">
  <Application.Resources>
    <vs:VaporsoftTheme/>
  </Application.Resources>
</Application>
```

- The main window is a `vs:AppWindow` and every screen a `vs:AppPage`, as in Avalonia. In the XAML, `xmlns` is WPF's own and `xmlns:vs="urn:vaporsoft"`; the classes derive from `AppWindow` and `AppPage`. `agent/recipes/wpf/MainWindow.xaml` is one to copy.
- A window that is no `AppWindow` gets its frame, colours and font from `Style="{DynamicResource Vs.Window}"` (or `Vs.Window.Lines`, `.Bench`, `.Chamber`, `.Rack`, `.Section`, `.Slide`).
- Change the theme with `((VaporsoftTheme)Application.Current.Resources).Choice = ThemeChoice.Dark;`.
- Plain controls have the look. Variants are styles: {{wpf}}.
- Text: `Style="{StaticResource Vs.Text.H2}"`, also `H1`, `H3`, `Lead`, `Body`, `Small`, `Row`, `Note`, `Key`, `Value`, `Mono`.
- Icons: `<vs:Icon Kind="search"/>`. Before the text of a button or in a text field: `vs:Icon.Lead="search"`. The placeholder of a field: `vs:Vs.Placeholder`.
- Files: `<vs:FileDrop Added="OnAdded"/>` takes dropped files, and `await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg" })` asks for them. Both as in Avalonia.
- Tools, pictures, dialogs and the other parts for the content are used as in Avalonia. A `RowMenu` is a `ContextMenu`, and the picture of a `PixelCanvas` a `BitmapSource`. WPF has no `PipsPager`.
- Other components: `agent/snippets/<Name>.xaml` in the package, ready to paste.

## WinUI 3

Windows App SDK 1.4 or later, .NET 10. The controls are those of the Avalonia list above, with the same names and properties.

```sh
dotnet add package Vaporsoft.DesignSystem.WinUI --version {{version}}
```

- `App.xaml` needs `<vs:VaporsoftTheme/>` in `Application.Resources` and nothing else, no `XamlControlsResources`. In WinUI, `xmlns:vs="using:Vaporsoft"`.
- Start from `agent/recipes/winui`: its project file runs as a plain exe.
- A `Window` has no width in XAML: call `Resize(1100, 720)` after `InitializeComponent()`. Set `DataContext = this` before it.
- Variants are styles: `Style="{StaticResource Vs.Button.Primary}"`, the same names as in WPF. A switch is a `ToggleSwitch`, several lines are `Vs.TextArea`.
- Text: `Style="{StaticResource Vs.Text.Note}"`. Colours: `{ThemeResource Vs.Brush.Ink}`.
- Icons: `<vs:Icon Kind="search"/>`, and `vs:Icon.Lead="search"` on a button or a text field.
- Files: `<vs:FileDrop Added="OnAdded"/>` takes dropped files, and `await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg" })`, from a window or a page, asks for them. Both as in Avalonia.
- Tools, pictures, dialogs and the other parts for the content are used as in Avalonia, but for a few names: the buttons of a dialog say `vs:Dialog.IsCancel` and `vs:Dialog.IsDefault`, a bar between two panes is a `vs:GridSplitter`, and the picture of a `PixelCanvas` is a `WriteableBitmap`.
- An order that people change: `vs:Reorder.IsEnabled="True"` on a ListView or a Table, and `Reorder.AddMovedHandler(list, Move)` in the code. A TreeView has `CanReorderItems` of its own.

## Web

Plain HTML and CSS, no framework. Chrome and Edge 111, Safari 16.2, Firefox 121, or later.

```sh
npm install @vaporsoft-dev/design-system@{{version}}
```

```html
<!doctype html>
<html lang="en" data-theme="light">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width">
  <link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/tokens/tokens.css">
  <link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/css/parts/core.min.css">
  <link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/css/parts/button.min.css">
  <link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/css/parts/app-page.min.css">
  <link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/css/parts/settings-row.min.css">
  <script src="node_modules/@vaporsoft-dev/design-system/js/vaporsoft.js" defer></script>
</head>
<body>
  <main class="app-page">
    <header class="app-head"><h1>Settings</h1></header>
    <section class="app-sec">
      <h2><i>01</i>Data</h2>
      <div class="app-box">
        <div class="set"><div><b>Export</b><small>As one file.</small></div><button class="btn" type="button">Export</button></div>
      </div>
    </section>
  </main>
</body>
</html>
```

- A page of an app is `app-page`; `app` puts a sidebar and a status bar around it. See AppPage and SettingsRow in the index, and `agent/recipes/web`.
- Copy the `html` of a component from the index and change the text. Do not invent classes: the ones that exist are in `classes`, and `variants` shows how they combine.
- Each component lists its stylesheets in `css`: load `core.min.css` first, then those. Or write the page and let the check print the lines: `npx vaporsoft-check page.html --css`. `css/vaporsoft.min.css` holds everything ({{cssAll}}) if you do not want to choose.
- A panel of a VS Code extension: load `vscode/vscode.css` after the styles, and it takes the colours of the theme that is on. The same folder has the four marks of a commit as an icon font and the numbers of the EditorBadge. Its README says how to use them.
- `data-theme` is `light` or `dark`, on `<html>` or on any wrapper.
- Colours, when you draw something yourself: `var(--ink)`. The names are the same as for XAML, in lower case with dashes: `--line-strong`. Words in code take `--code-string` and the like, a terminal `--term-red`, and a theme for another program `--theme-ground`: all of them are in the README of ThemePalette.
- The script makes controls respond. It needs no setup, also for content added later. A `drop` gives its files with the event `vs:files`, and `vsFiles.open` asks for files your app lists; see the README of FileDrop and FilePicker. `vsDialog.open(dialog)` shows a `dlg` over the page and gives the `value` of the button that was pressed.
- A menu, popover, calendar, drawer or palette opens from a button with `aria-haspopup="menu"` or `"dialog"`: write the part `hidden` right after it, or name it in `aria-controls`. `data-menu="id"` opens a menu by the other mouse button. `data-tip="Copy"` is a tooltip, `data-card="id"` a HoverCard, and `vsToast.show('Saved', { action: 'Undo', run })` a toast.
- Controls send `change`. `vsValue.get(el)` and `vsValue.set(el, value)` read and set the ones that are not an `<input>`, and `data-name` sends them with a form.
- An icon by name: `<svg class="i" aria-hidden="true"><use href="node_modules/@vaporsoft-dev/design-system/icons/glyphs.svg#search-16"/></svg>`. Leave out `-16` above 20 px. The file must come from the same site as the page.

Which component:

{{web}}

## Icons

{{iconCount}} icons, by name, the same on every platform. Find one by a word: `grep -i '"network"' agent/index.json`. 

{{icons}}

File types are `file/pdf`, folders `folder/music`, places `place/trash`: {{otherIcons}}.

## Check your work

1. Run `npx vaporsoft-check <folder>` (without the npm package: `npx -p @vaporsoft-dev/design-system@{{version}} vaporsoft-check <folder>`). It reads `.html`, `.axaml`, `.xaml` and `.cs` files and names every unknown icon and class, missing stylesheet, and font, colour or corner that is set by hand.
2. Build. The compiler checks the properties, allowed values and bindings of Avalonia and WPF.
3. Look at the page in light and in dark, at the smallest size the window allows.
4. An unknown icon is a crossed box. The log names it and the closest one: search for `Vaporsoft:` (on Avalonia with `LogToTrace()` in `Program.cs`).
