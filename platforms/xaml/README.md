# Vaporsoft for XAML: Avalonia, WPF and WinUI 3

The colours, type, icons and components of the web system, in XAML.

| | Avalonia | WPF | WinUI 3 |
| --- | --- | --- | --- |
| Install | `Vaporsoft.DesignSystem.Avalonia` | `Vaporsoft.DesignSystem.Wpf` | `Vaporsoft.DesignSystem.WinUI` |
| Needs | Avalonia 12.2 or later in 12, .NET 10 | .NET 10 on Windows | Windows App SDK 1.4 or later |
| Set up | one line | one line | one line |
| Colours, type, icons | yes | yes | yes |
| Plain controls with the look | all of them | the common ones | the common ones |
| Window frame | `vs:AppWindow` | `vs:AppWindow`, or `Vs.Window` styles | `vs:AppWindow`, or `VsTitleBar` |
| Controls for whole apps | yes: page, sidebar, settings rows, table, charts, dialog, command palette, dates, searchable select, code, toolbar, pixel canvas, gallery, … | the same | the same |
| File picker, drop area for files | `vs:FilePicker`, `vs:FileDrop` | the same | the same |
| Trimming and native AOT | yes | no, WPF cannot | not tested |

**For an AI agent:** `agent/llms.txt` in the package says how to set up and which control is for what. `agent/index.json` has every control with its properties and an example, `agent/recipes` whole screens for each platform, and `agent/snippets` the components that are not controls, ready to paste.

The install commands below need `--prerelease` as long as every version is an alpha, beta or rc: NuGet refuses them without it. To pin a version, write `--version <version>` in its place.

## Avalonia

```sh
dotnet add package Vaporsoft.DesignSystem.Avalonia --prerelease
```

```xml
<Application xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vs="urn:vaporsoft" x:Class="Sample.App" RequestedThemeVariant="Default">
  <Application.Styles>
    <vs:VaporsoftTheme/>
  </Application.Styles>
</Application>
```

That is all: no `FluentTheme`, no resource includes, no fonts to add. Colours follow `RequestedThemeVariant`, plain controls have the look, and variants are classes: `<Button Classes="primary small" vs:Icon.Lead="save" Content="Save"/>`.

A page of an app, the same on all three platforms:

```xml
<vs:AppPage Title="Settings">
  <vs:Section Number="01" Title="General">
    <vs:SettingsRow Title="Theme" Help="System follows the computer."><vs:ThemeSwitch/></vs:SettingsRow>
    <vs:SettingsRow Title="Start with the computer"><ToggleSwitch/></vs:SettingsRow>
  </vs:Section>
</vs:AppPage>
```

The fonts are two assemblies of their own. An app that has its own fonts, or shows no Japanese, leaves them out in its project file:

```xml
<VaporsoftFonts>Latin</VaporsoftFonts>  <!-- All (default), Latin or None -->
```

Text then uses the system's fonts. `All` adds 2.2 MB to an app, `Latin` 1.0 MB.

An app that sets its theme up by hand can include the files one by one instead: `Vaporsoft.Theme`, `Tokens` and `Glyphs` in the resources, `Text`, `Controls` and `Chrome` in the styles, each as `avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.<Name>.axaml`.

### Add one control to an existing Fluent app

For a gradual migration, keep the app's existing theme as the single owner. Do not add `VaporsoftTheme` alongside `FluentTheme`: the kit already includes Fluent, and a global replacement can change template parts and measurements that existing editors and dialogs depend on.

For a `RangeSlider`, put this panel in the view that needs it. The panel imports the two resource dictionaries (`Vaporsoft.Theme` for light/dark brushes and `Vaporsoft.Tokens` for measurements and type), then adds `Vaporsoft.Kit` to its own styles. The host still owns theme selection and ordinary controls outside the panel do not see the kit resources.

```xml
<StackPanel xmlns="https://github.com/avaloniaui" xmlns:vs="urn:vaporsoft">
  <StackPanel.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Theme.axaml"/>
        <ResourceInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Tokens.axaml"/>
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </StackPanel.Resources>
  <StackPanel.Styles>
    <StyleInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Kit.axaml"/>
  </StackPanel.Styles>
  <vs:RangeSlider Width="220" Minimum="0" Maximum="100" Start="20" End="80" Step="1"/>
</StackPanel>
```

Keep the Avalonia package family aligned, including the headless test host. The example exercises both handles, keyboard input, focus returning to the original editor field and switching from light to dark and back. The panel does not install the automatic high-contrast override of the full theme or establish that popups and detached windows inherit panel resources. Check those paths and each additional control in the real host before adopting more of the kit.

## WPF

```sh
dotnet add package Vaporsoft.DesignSystem.Wpf --prerelease
```

```xml
<Application x:Class="Sample.App" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:vs="urn:vaporsoft" StartupUri="MainWindow.xaml">
  <Application.Resources>
    <vs:VaporsoftTheme/>
  </Application.Resources>
</Application>
```

`Choice="System"` (the default), `Light` or `Dark` picks the theme, also while the app runs. Give each window a frame, which also sets its colours and font: `Style="{DynamicResource Vs.Window}"`. Variants of controls are styles, `Style="{StaticResource Vs.Button.Primary.Small}"`, and icons are `<vs:Icon Kind="search"/>`.

A page looks as in Avalonia above, with `CheckBox Style="{StaticResource Vs.Switch}"` for a switch. `agent/recipes/wpf` is a whole app.

WPF text has no letter spacing, so tracking on labels and buttons is left out. The fonts (2.2 MB) are part of the assembly and cannot be left out.

## The files

Almost every file is generated by `npm run xaml`: colours and type from `tokens/tokens.json`, icons from `icons/`, and control styles and snippets from the web's CSS and HTML, so the values match the web. Written by hand are the window chrome (`shared/VsTitleBar.cs`, `ChromeKey.cs`, `ChromeParts.cs` and `ChromeSkin.cs` for all three, and `Vaporsoft.Chrome`, `VsChrome.cs` and `VsWindowFrame.cs` for what a window needs on each), the behaviour of the controls (`Kit.cs`, `Table.cs`, `Charts.cs`, `Icon.cs`, `Vs.cs`, `VaporsoftTheme.cs`), and their looks (`Vaporsoft.Base`, `Vaporsoft.Kit`). The properties of the controls, with their documentation, come from `scripts/xaml/kit.mjs` for all three platforms. What all three share is in `shared`, and what WPF and WinUI 3 share in `windows`.

| File | WPF | WinUI 3 | Avalonia |
| --- | --- | --- | --- |
| Light and dark colours, swapped by your app | `Colors.Light`, `Colors.Dark` | | `Colors.Light`, `Colors.Dark` |
| Both colour sets, following the app theme | | `Theme` | `Theme` |
| Fonts, type sizes, spacing, radius, focus ring, shadows | `Tokens` | `Tokens` | `Tokens` |
| Text styles | `Tokens` (`Vs.Text.H1`) | `Tokens` (`Vs.Text.H1`) | `Text` (`Classes="h1"`) |
| Glyphs (436, each for 24 and 16 px) | `Glyphs` | `Glyphs` | `Glyphs` |
| File, folder, place and app icons (485 per theme) | `Icons.Light`, `Icons.Dark` | `Icons.Light`, `Icons.Dark` | `vs:Icon`, or `Icons.Light` (follows the theme) |
| Control styles from the web | `Controls` | `Controls` | `Controls` |
| The other plain controls, and the controls for whole apps | `Base`, `Kit`, `Files` | `Base`, `Kit`, `Files` | `Base`, `Kit` |
| Everything at once | `vs:VaporsoftTheme` | `vs:VaporsoftTheme` | `vs:VaporsoftTheme` |
| Custom window chrome: frame, title bar and its parts, resize edges | `Chrome` (`Vs.Window`, `.Lines`, `.Bench`, `.Chamber`, `.Rack`, `.Section`, `.Slide` styles) | `VsTitleBar` control | `Chrome` (`VsWindowFrame` control) |

Every file name starts with `Vaporsoft.`.

## Keys

- **Colours:** `Vs.Color.<Token>` and `Vs.Brush.<Token>`, for example `Vs.Brush.Bg`, `Vs.Brush.LineStrong`, `Vs.Brush.CarmineFill`. `Vs.Brush.Scrim` is the dialog backdrop (overlay at 48% light, 64% dark).
- **Fonts:** `Vs.Font.Display`, `Heading`, `Body`, `Mono`, `Kanji`.
- **Type:** `Vs.FontSize.H1`, `Vs.LineHeight.H1`, `Vs.LetterSpacing.H1` for every text style.
- **Spacing:** `Vs.Space.4` (a number) and `Vs.Space.4.Thickness`.
- **Radius:** `Vs.Radius.Sm`, `Md`, `Lg`, `Xl`, `None`. Use an `Ellipse` for radios and status dots.
- **Focus ring:** `Vs.Brush.FocusRing` and `Vs.FocusRing.Thickness`. Avalonia also gets `Vs.Shadow.Focus` and `Vs.Shadow.Lift` as `BoxShadows`.
- **Glyphs:** `Vs.Glyph.<name>` (24 master) and `Vs.Glyph.<name>-16`. WPF and Avalonia also get `Vs.Glyph.<name>.Stroke` and `.Fill` geometries.
- **Icons:** `Vs.File.pdf`, `Vs.File.pdf-32`, `Vs.File.pdf-16`, `Vs.Folder.<name>`, `Vs.Place.<name>`, `Vs.App.<name>`, `Vs.App.<name>-16`.

## Fonts

The type uses Michroma, Space Grotesk, Inter, JetBrains Mono and Noto Sans JP. The packages carry them, and the five `Vs.Font.*` keys already point at them: there is nothing to add. WinUI 3 finds the weights of a font only within one file, so its fonts are collections, made by `scripts/fonts/collection.mjs`.

The files hold Latin, Greek and Cyrillic, and for Noto Sans JP kana and the 2,965 kanji of JIS level 1. Other characters come from the system's fonts. All five are under the SIL Open Font License 1.1; the licences are in each package's `fonts` folder, and in the WinUI 3 package beside the fonts. `scripts/fonts/build-fonts.mjs` builds the files.

Icon labels (PDF, EPUB and the app kanji) are drawn as shapes, so icons look the same with or without the fonts.

## WinUI 3

```sh
dotnet add package Vaporsoft.DesignSystem.WinUI --prerelease
```

```xml
<Application xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vs="using:Vaporsoft" x:Class="Sample.App">
  <Application.Resources>
    <vs:VaporsoftTheme/>
  </Application.Resources>
</Application>
```

That is all: no `XamlControlsResources` to merge, no fonts to add. Colours follow the app theme: use `{ThemeResource Vs.Brush.Bg}`. A page looks as in Avalonia above, and `agent/recipes/winui` is a whole app. The package has no component snippets.

A `Window` in WinUI 3 has no width: call `Resize(1100, 720)` of `vs:AppWindow` after `InitializeComponent()`.

`vs:AppWindow` has the window frame, with `Look="Lines"`, `Bench`, `Chamber`, `Rack`, `Section` or `Slide` for another one. For a window of your own, put a title bar in the first row of its content and attach it after `InitializeComponent()`:

```xml
<Window xmlns:vs="using:Vaporsoft">
  <Grid>
    <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition/></Grid.RowDefinitions>
    <vs:VsTitleBar x:Name="TitleBar" Title="Kata" Subtitle="sensors" Mark="形" Look="Tray" ShowPin="True" ShowFullScreen="True">
      <vs:VsTitleBar.Tools>
        <vs:HistoryKeys CanGoBack="True"/>
        <vs:CommandField Text="Search or run a command"/>
      </vs:VsTitleBar.Tools>
    </vs:VsTitleBar>
    <!-- the window's content in Grid.Row="1" -->
  </Grid>
</Window>
```

```csharp
public MainWindow()
{
    InitializeComponent();
    VsChrome.Attach(this, TitleBar);   // dispose the result to unwire
}
```

`VsChrome.Attach` hides the system caption buttons (`OverlappedPresenter.SetBorderAndTitleBar(true, false)`, so the border, resize edges and shadow stay native), marks the bar as the drag region with `InputNonClientPointerSource`, and marks the minimise, maximise and close keys as Windows' own caption buttons, so Windows 11 shows snap layouts on the maximise key. Pass `VsCaptionKeys.Xaml` to run all the keys from XAML instead (no snap layouts). It needs Windows App SDK 1.4 or later; the project is built and tested with 2.7.2.

## Window chrome

A window drawn by the design system, in seven looks: `Lines`, `Bench`, `Tray`, `Chamber`, `Rack`, `Section` and `Slide`. The parts to add, such as an app menu, pages, tabs or a read-only switch, are controls of their own. They fit every window, and each window has its own place and form for them.

- **`vs:AppWindow`** has all of it on the three platforms: `Look`, `Tools`, `ShowPin`, `ShowSnap` and the rest have the same names.
- **Avalonia:** for a window of your own, put a `VsWindowFrame` in it and set `DrivesWindow="True"` (or call `VsChrome.Attach(window, frame)`).
- **Avalonia page corners:** `AppWindow.PageCornerRadius` and `VsWindowFrame.PageCornerRadius` override only the interior page sheet of **Tray**. Omit or clear the property to retain the current look (Tray normally rounds just its top-left corner by 8 DIPs beside an open sidebar). Use `PageCornerRadius="0"` for a square join, or e.g. `PageCornerRadius="8,0,0,8"` for left-side corners. Values are non-negative DIPs, clockwise from top left. The paint, content, tab/command rows and footer meet at that contour. This does not move the sidebar, change other looks, or round the OS window/caption. Natural selects Tray on Windows, Chamber on macOS and Bench elsewhere; Lines is an explicit terminal-style profile. WPF's attached window chrome and WinUI's composed title bar do not currently expose this override.
- **WPF:** give a window the style `Vs.Window` (Tray), `Vs.Window.Lines`, `Vs.Window.Bench`, `Vs.Window.Chamber`, `Vs.Window.Rack`, `Vs.Window.Section` or `Vs.Window.Slide`, and fill it with the attached properties of `vs:VsChrome`.
- **WinUI 3:** put a `VsTitleBar` in the window and call `VsChrome.Attach(window, bar)` (see WinUI 3 above).

`components/WindowChrome/README.md` has the windows, properties and states, and `components/ChromeParts/README.md` the parts.

A window is one record in `shared/ChromeLook.cs`: its sizes, and a plan for each row and column that says which part stands there in which form. `shared/VsWindowStage.cs` lays the rows out around the page, `shared/VsTitleBar.cs` gives the parts to them, and the parts (`ChromeKey.cs`, `ChromeParts.cs`) draw themselves in the form they are given. So a change of a window is a change there, for all three platforms.

`npm run check:clip:xaml` renders the Avalonia windows with their parts in light and dark, and `npm run check:xaml` tests what they do. WPF and WinUI don't run on Linux: `npm run check` reads their XAML, and on Windows `npm run check:wpf` and `npm run check:winui` run every window and part, every control and the sample app.

## Glyphs and icons

`<vs:Icon Kind="search"/>` draws an icon by name, in the colour of the text around it, and takes the 16 px drawing by itself. File types, folders, places and apps have a prefix: `file/pdf`, `folder/music`, `place/trash`, `app/akira-win`. An unknown name draws a crossed box and is reported in the log.

The icons are also templates:

```xml
<ContentControl Template="{StaticResource Vs.Glyph.search}" Width="24" Height="24" Foreground="{DynamicResource Vs.Brush.Ink}"/>
<ContentControl Template="{StaticResource Vs.Glyph.search-16}" Width="16" Height="16"/>
<ContentControl Template="{StaticResource Vs.File.pdf}" Width="64" Height="64"/>
```

Use the `-16` glyph at 16 px: it has the heavier 2 px stroke from the icon rules. In WinUI 3, use `{ThemeResource}` instead of `{DynamicResource}`.

## Controls and component snippets

Every component's HTML snippet is converted to WPF and Avalonia on each build. The results sit next to the HTML as `components/<Name>/snippet.wpf.xaml` and `snippet.avalonia.axaml`. Storybook's code view has an HTML / WPF / Avalonia switch, and `components/index.json` lists both files for agents under each component's `xaml` field. `platforms/xaml/snippets.json` lists them, and would give the reason for any snippet that can't be matched.

The snippets use the control styles in `Controls`:

- **Avalonia:** the web's short classes next to the readable ones, `<Button Classes="btn p">`, `<TextBox Classes="iw">`, `<ComboBox Classes="sel">`, `<Slider Classes="sld">`.
- **WPF:** keyed styles with the same names, `Style="{StaticResource Vs.btn.p}"`. WPF has no corner radius, placeholder or inner content on controls, so the package adds them as attached properties: `xmlns:vs="urn:vaporsoft"`, then `vs:Vs.CornerRadius`, `vs:Vs.Placeholder`, `vs:Vs.Leading` and `vs:Vs.Trailing`.

Buttons that the web styles through their place in the markup (tabs, segmented toggles, icon buttons in a toolbar) get a style named after their classes and context, such as `Vs.tabs-tab` or `Classes="seg-button"`. Inline SVGs that aren't icons are drawn as paths.

Every snippet converts. What CSS does beyond boxes and text is drawn with what XAML has:

- **Positioned parts** (badges, dots, rails, arrows, overlays) sit in a `vs:Layer` panel around their positioned ancestor, placed from its edges like CSS absolute boxes: `vs:Layer.Left="50%+21"`, `vs:Layer.Top`, `Right`, `Bottom`, `BoxWidth`, `BoxHeight`, and `ShiftX`/`ShiftY` for a translate by a share of the part's own size. `Ratio` on a layer keeps an `aspect-ratio`.
- **Backgrounds:** gradients become gradient brushes, and small repeating patterns (dot grids, rules, checkerboards) and dashed or dotted borders become tiled drawing brushes. Each is a resource with a light and a dark version in `Colors` and `Theme`, so it follows the theme.
- **Transforms** become `RenderTransform`; **animations** from the stylesheet's `@keyframes` become a style animation on Avalonia and a storyboard that starts on `Loaded` on WPF (opacity, transform, and a background that changes colour, drawn as a second layer that fades). Stepped animations hold each value, as `steps()` does.
- **Drawings with text** (charts, flow diagrams, app icons) keep their labels as text, placed on the drawing's baseline.
- **Tables** are a Grid; a box that scrolls is a `ScrollViewer`; a code block's line numbers are written out.
- **Behaviour,** as the page script does on the web, from `Behaviours.cs` in each package:
  - `vs:Copy.Text` on a copy button copies its code block and reads Copied for a moment.
  - `vs:Code.Digits` makes a code input take digits and show them in its boxes.
  - `vs:Disclosure.IsOpen` on an accordion heading opens and closes the section after it on click, Enter or Space; parts with `vs:Disclosure.Turn` (the chevron) turn while it is open. A closed section is in the XAML, hidden until opened.
  - `vs:Tags.Input` on a tag field adds a tag on Enter or a comma (skipping one that is already there) and removes the last on Backspace in an empty field; a chip's button removes its tag. The chips are an `ItemsControl` of strings drawn with the chip template, so an app can bind its own list to `ItemsSource`.

Outer shadows are drawn on Avalonia (`BoxShadow`) and left out on WPF. A frosted header (`backdrop-filter`) keeps its see-through background without the blur, since neither framework blurs what's behind a control. Text is laid out by each framework, so line breaks and font rendering can differ by a pixel or two from the browser.

Viewport units (`vw`, `vh`) are read at a 1280 by 800 window, so text sized with `clamp()` takes its desktop size.

## NuGet

`wpf/Vaporsoft.DesignSystem.Wpf.csproj` and `avalonia/Vaporsoft.DesignSystem.Avalonia.csproj` pack these files with `dotnet pack -c Release -p:Version=$(node scripts/version.mjs)`, the same version CI gives the npm package. Without `-p:Version`, `Directory.Build.props` uses the version in `package.json`. The WPF project builds on Linux and macOS too, because it sets `EnableWindowsTargeting`.

## Regenerating

```sh
npm run xaml          # tokens, icons, control styles and snippets (also runs in npm run generate)
npm run xaml:outline  # only when an icon label gains a new character; see scripts/xaml/outline-text.mjs
```
