# Changelog

Every package (npm `@vaporsoft-dev/design-system`, NuGet `Vaporsoft.DesignSystem.Wpf`, `Vaporsoft.DesignSystem.WinUI` and `Vaporsoft.DesignSystem.Avalonia`) shares one version, the one in `package.json`, tagged `v<version>` when released. Each change that raises the version adds its lines under that version's heading (see README, Versions).

## 0.3.0-alpha

New for WPF and WinUI 3:

- WPF has the controls for whole pages that Avalonia has, with the same names and properties: `vs:AppWindow`, `AppPage`, `Section`, `SettingsRow`, `Sidebar`, `Table`, `DetailList`, `Stat`, `Meter`, `LineChart`, `Segments`, `ThemeSwitch`, `StatusBar`, `EmptyState`, `NotificationList`, `Toast` and the rest. A class of your own that derives from one keeps its look.
- WPF's own `Menu`, `ContextMenu`, `ToolTip`, `ScrollBar`, `TabControl`, `ListBox`, `ProgressBar`, `Expander`, `PasswordBox`, `ToggleButton` and `Separator` have the look without a style.
- `vs:Icon.Lead` puts an icon before the text of a WPF button or in a text field, and buttons write their labels in capitals.
- WinUI 3 has a NuGet package, `Vaporsoft.DesignSystem.WinUI`, with one line of setup (`<vs:VaporsoftTheme/>`), its fonts, styles for the plain controls, `vs:Icon` and the same controls for whole pages.
- `FilePicker` and `FileDrop` for WinUI 3, as in Avalonia and WPF: `await FilePicker.ShowAsync(this)` opens files, saves under a name or chooses a folder, and `vs:FileDrop` takes dropped files and shows the progress of each.
- Recipes for WPF and WinUI 3: `agent/recipes/wpf` and `agent/recipes/winui`, a whole sample app each.

Changed:

- `Stat` and `Detail` have `Format`, such as `Format="{}{0:N0} MB"`, because a binding's own StringFormat does nothing on a value that is no text.
- Folders and places have drawings for 16 and 32 px, so they stay sharp in lists.
- The previews use a fictional person as sample content.

Fixed:

- Text in WPF and WinUI 3 stands in the middle of its line, as on the web. It stood one or two pixels too low beside a button, a field or an icon.
- The checks of every platform fail when a button beside a text field is not level with it.
- The text in a WPF text field starts where its placeholder stood; it stood 14 px too far to the right.
- The places Desktop and Music in the file picker have an icon.
- `Tools` of an Avalonia `AppWindow` show in the title bar; they never did.
- Buttons in the Studio title bar are light in the light theme too, on every platform; they were black on ink.
- WPF snippets keep the gaps between their columns (SectionHead, CommandPalette, ShortcutSheet, DetailList and others), and boxes of a set width are no longer cut off (Loader, Pager).
- Snippets for WPF and Avalonia: the sort arrow of Table stands beside its title, the cells of a row share one middle, the line of ActivityList runs behind its icons, and the labels of CompareSlider can be read in the dark theme.
- The WinUI sample hides the details when no device is selected.

## 0.2.0-alpha

New on the web, for Avalonia and for WPF:

- **FilePicker**, a dialog to open files, save under a name or choose a folder: places, the way to the open folder, search, sorting, file types, keyboard, and a question before it replaces a file. On the web `vsFiles.open(dialog, { read })` shows what your app lists; in Avalonia and WPF `await FilePicker.ShowAsync(this)` shows the disk.
- **FileDrop** works: it takes files by drop or by click, refuses wrong types and sizes, and lists each file with its progress, Cancel and Retry. On the web the files are in the input and in the event `vs:files`; in Avalonia and WPF it is the control `vs:FileDrop`.

Changed:

- The loom fills one square at a time, left to right and row by row: each goes from 1% to 100% carmine before the next one starts, and full squares stay. That holds for the loader, the loom of Motion, and the loom of Progress and `Meter`.
- The loom of Progress takes its value from `--v`, as the other bars do. Its classes `on` and `pt` are gone.
- A Select sends `change` when its choice changes.

## 0.1.0-alpha

An app can now be built from the package alone, by a person or an AI agent.

**Breaking for Avalonia apps:**

- `Vaporsoft.Controls.axaml` now styles plain controls. A `Button`, `CheckBox`, `RadioButton`, `ToggleSwitch`, `TextBox`, `ComboBox` or `Slider` without a class gets the look of the design system. To keep another look on one control, set its `Theme`.
- `Vaporsoft.Icons.Light.axaml` and `Vaporsoft.Icons.Dark.axaml` hold the same icons, and both follow the theme of the app. One of them is enough.
- The package needs `Avalonia.Themes.Fluent`, which NuGet installs with it.

**Breaking for WPF apps:**

- Merging `Vaporsoft.Controls.xaml` styles plain controls too. To keep another look on one control, set its `Style`.

**Breaking for websites:**

- The rules for a bare `form`, `label` and `footer` are gone, because they reached into every page. Use the classes `fld` and `ftr`.
- Parts of the stylesheet hold what their names say: `button.min.css` has the buttons, `text-field.min.css` the fields and `table.min.css` the tables, which were in other parts. Empty parts are gone. `npx vaporsoft-check page.html --css` prints the parts a page needs.
- The npm package no longer carries the showcase of each component (`preview.html`), the XAML snippets, the sources of the CSS, the app icons and most of `docs`. They are in the repository, and the XAML snippets in the NuGet packages.

New for AI agents, in every package and with Storybook:

- `agent/llms.txt`, a short guide: how to set up, the rules, and which component is for what.
- `agent/index.json`, every component of every platform on one line, with its purpose, properties or classes, and an example; and every icon with words to search by.
- `agent/recipes`, whole screens that work: settings, a list with details, a dashboard, sign-in, and the empty, loading and error states. The tests open all of them.
- `npx vaporsoft-check src` names unknown icons and classes, missing stylesheets, and fonts, colours and corners that are set by hand.
- `agent/snippets` in the NuGet packages: every component that is not a control, ready to paste.

New for Avalonia:

- One line sets everything up: `<vs:VaporsoftTheme/>` in `Application.Styles`, with `xmlns:vs="urn:vaporsoft"`.
- Icons by name: `<vs:Icon Kind="search"/>`, and `vs:Icon.Lead="plus"` before the text of a button or in front of a text box. An unknown name draws a crossed box and logs the closest name.
- Whole screens: `AppWindow`, `AppPage`, `PageHeader`, `Section`, `Caption`, `Sidebar` and `StatusBar`.
- Lists that take their rows from a list: `Table` (sorting, selection, keyboard, only the rows in view are made), `DetailList`, `Segments` and `NotificationList`.
- `SettingsRow`, `ThemeSwitch`, `Stat`, `Meter`, `LineChart`, `SpecChip`, `Status`, `PlatformBadge`, `Seal`, `EmptyState` and `Toast`.
- Menus, tooltips, flyouts, scrollbars, tabs, list boxes, progress bars and expanders have the look of the design system.
- Readable names for variants: `Classes="primary small"`. The short names of the web (`btn p sm`) still work.
- The fonts are optional: `<VaporsoftFonts>Latin</VaporsoftFonts>` in the project file leaves out the Japanese one, `None` leaves out all.
- Every public type and member has documentation, which the package now carries, and the package can be trimmed and compiled ahead of time.

New for WPF:

- One line sets everything up: `<vs:VaporsoftTheme/>` in `Application.Resources`. `Choice` follows the computer or picks light or dark while the app runs.
- `<vs:Icon Kind="search"/>`, and styles with readable names: `Vs.Button.Primary.Small`, `Vs.Switch`, `Vs.TextArea`.

New for websites:

- `AppPage` and `SettingsRow`: the frame, head, sections and rows of an app, with classes only.
- `icons/glyphs.svg` draws a glyph by name: `<use href="glyphs.svg#search-16"/>`.

New on every platform:

- High contrast: websites take the person's own colours, and Avalonia and WPF draw lines and quiet text in ink. It follows the computer.
- Text styles for apps in XAML: `row`, `note`, `key` and `value`.

Faster:

- A page with kanji loads 15 KB of the Japanese font instead of 535 KB: the font is in small files, and the browser takes the ones it needs.
- An Avalonia window with 400 icons shows its first frame in 776 ms instead of 924 ms and uses 13 MB instead of 18 MB.
- The library itself is 0.6 MB instead of 4.5 MB. The fonts are beside it.

Fixed:

- The icon in a small ghost icon button was squeezed to 12 px, on the web and in XAML.
- The message below a web field with an error has the colour of the error.

## 0.0.3-alpha

**Breaking if you copy the CSS files by hand:** the stylesheet now loads its fonts from the package's `fonts` folder instead of Google Fonts. Copy `fonts` next to `css`, or the text falls back to the system's fonts. Pages that load the stylesheet from npm or a CDN need no change.

- The fonts are in the packages. WPF and Avalonia apps get Michroma, Space Grotesk, Inter, JetBrains Mono and Noto Sans JP (kana and the 2,965 kanji of JIS level 1) with nothing to set up. The fonts are under the SIL Open Font License 1.1.
- Fixed `Vaporsoft.Controls.xaml` on WPF, which did not load at all: two styles had the key `Vs.sel`. A button that looks like a select is now `Vs.sel-button` (`Button.sel-button` on Avalonia).
- Fixed the focus ring on Avalonia, which was cut off around every control and so did not show on buttons.
- Check boxes on WPF and Avalonia draw their check mark and have a mixed state. Check boxes, radio buttons and switches show the focus ring around the box, and keep no gap when they have no label.
- The Avalonia select no longer paints a second background behind the selected item, and sits in the middle of its row.
- Tabs in a Studio title bar on Avalonia use the ink bar's own colours in both themes.
- Lines in the converted `CodeBlock` and `Terminal` snippets stay on one line.
- Glyphs are sharp at 16 px: 65 were redrawn, and each has its own 16 px drawing on the pixel grid.
- New glyphs: `motherboard`, `firmware`, `desktop-computer`, `partition`, `storage-volume`, `ethernet-port`, `windows`, `macos` and `linux`.
- App and tray icons as `.png` and `.ico` files in `icons/apps`. Akira's mark is 彰.
- New checks: `npm run check:xaml` tests the Avalonia controls, `npm run check:wpf` opens every WPF snippet (Windows). The other checks now run on Windows and macOS as well as Linux.

## 0.0.2-alpha

- Fixed the release run's npm step, which read the package file's path as a GitHub repository. This is the first full version on npm; 0.0.1-alpha is on NuGet only.

## 0.0.1-alpha

First release of the Vaporsoft clean-room design system.

- Tokens, `vaporsoft.css`, `vaporsoft.min.css` and one CSS part per component, with `vaporsoft.js` for the controls.
- Every component with a copyable snippet, a bare starter page and commit-pinned links.
- The icon and glyph sets in light and dark.
- WPF and Avalonia resources generated from the same tokens, with the snippets converted to XAML.
- Releases: one hand-set version checked in CI, a `v<version>` tag per release, npm and NuGet published with trusted publishing.
- MIT license, in the repo and in the npm and NuGet packages.
- The npm package is `@vaporsoft-dev/design-system`, matching the GitHub organization; the `@vaporsoft` name on npm belongs to someone else.

## 0.0.0-alpha

Starting point. Reserves the package name on npm so its trusted publisher can be set.
