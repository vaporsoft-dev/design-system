# Vaporsoft for XAML: WPF, WinUI 3 and Avalonia

The same design tokens and icons as the web system, as XAML resource dictionaries. Every file here is generated from `tokens/tokens.json` and `icons/` by `npm run xaml`, so the values always match the web exactly. Don't edit them by hand.

| File | WPF | WinUI 3 | Avalonia |
| --- | --- | --- | --- |
| Light and dark colours, swapped by your app | `Colors.Light`, `Colors.Dark` | | `Colors.Light`, `Colors.Dark` |
| Both colour sets, following the app theme | | `Theme` | `Theme` |
| Fonts, type sizes, spacing, radius, focus ring, shadows | `Tokens` | `Tokens` | `Tokens` |
| Text styles | `Tokens` (`Vs.Text.H1`) | `Tokens` (`Vs.Text.H1`) | `Text` (`Classes="h1"`) |
| One-colour glyphs (586) | `Glyphs` | `Glyphs` | `Glyphs` |
| File, folder, place and app icons (485 per theme) | `Icons.Light`, `Icons.Dark` | `Icons.Light`, `Icons.Dark` | `Icons.Light`, `Icons.Dark` |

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

The type uses Michroma, Space Grotesk, Inter, JetBrains Mono and Noto Sans JP, all under the SIL Open Font License. Add the font files to your app and override the five `Vs.Font.*` keys with your font URIs, for example `pack://application:,,,/Fonts/#Inter` in WPF or `avares://MyApp/Assets/Fonts#Inter` in Avalonia. Without them, text falls back to Segoe UI and Cascadia Mono.

Icon labels (PDF, EPUB and the app kanji) are drawn as shapes, so icons look the same with or without the fonts.

## WPF

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Vaporsoft.Colors.Light.xaml"/>
      <ResourceDictionary Source="pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Vaporsoft.Tokens.xaml"/>
      <ResourceDictionary Source="pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Vaporsoft.Glyphs.xaml"/>
      <ResourceDictionary Source="pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Vaporsoft.Icons.Light.xaml"/>
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

Switch themes by replacing the `Colors` and `Icons` dictionaries with their `.Dark` files, and use `{DynamicResource Vs.Brush.Bg}` wherever a colour should follow the switch. WPF text has no letter spacing, so the label style's 0.22em tracking is left out.

## WinUI 3

Copy the `winui` folder into your app (or a class library), then merge it:

```xml
<ResourceDictionary.MergedDictionaries>
  <XamlControlsResources xmlns="using:Microsoft.UI.Xaml.Controls"/>
  <ResourceDictionary Source="ms-appx:///Vaporsoft/Vaporsoft.Theme.xaml"/>
  <ResourceDictionary Source="ms-appx:///Vaporsoft/Vaporsoft.Tokens.xaml"/>
  <ResourceDictionary Source="ms-appx:///Vaporsoft/Vaporsoft.Glyphs.xaml"/>
</ResourceDictionary.MergedDictionaries>
```

Colours follow the app theme on their own: use `{ThemeResource Vs.Brush.Bg}`. The dark set is keyed `Default`, which WinUI also uses for high contrast. For icons, merge `Icons.Light` or `Icons.Dark`, or put each in a `ThemeDictionaries` entry of your own.

## Avalonia

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Theme.axaml"/>
      <ResourceInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Tokens.axaml"/>
      <ResourceInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Glyphs.axaml"/>
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
<Application.Styles>
  <StyleInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Text.axaml"/>
</Application.Styles>
```

`Theme` follows `RequestedThemeVariant`: use `{DynamicResource Vs.Brush.Bg}`. To swap by hand instead, merge `Colors.Light` or `Colors.Dark`. The package targets Avalonia 12.

## Glyphs and icons

Glyphs take the control's `Foreground`, like `currentColor` on the web:

```xml
<ContentControl Template="{StaticResource Vs.Glyph.search}" Width="24" Height="24" Foreground="{DynamicResource Vs.Brush.Ink}"/>
<ContentControl Template="{StaticResource Vs.Glyph.search-16}" Width="16" Height="16"/>
<ContentControl Template="{StaticResource Vs.File.pdf}" Width="64" Height="64"/>
```

Use the `-16` glyph at 16 px: it has the heavier 2 px stroke from the icon rules. In WinUI 3, use `{ThemeResource}` instead of `{DynamicResource}`.

## NuGet

`wpf/Vaporsoft.DesignSystem.Wpf.csproj` and `avalonia/Vaporsoft.DesignSystem.Avalonia.csproj` pack these files with `dotnet pack -c Release -p:Version=$(node scripts/version.mjs)`, the same version CI gives the npm package. Without `-p:Version`, `Directory.Build.props` uses the version in `package.json`. The WPF project builds on Linux and macOS too, because it sets `EnableWindowsTargeting`.

## Regenerating

```sh
npm run xaml          # tokens and icons -> platforms/xaml (also runs in npm run generate)
npm run xaml:outline  # only when an icon label gains a new character; see scripts/xaml/outline-text.mjs
```
