# Changelog

Every package (npm `@vaporsoft-dev/design-system`, NuGet `Vaporsoft.DesignSystem.Wpf`, `Vaporsoft.DesignSystem.WinUI` and `Vaporsoft.DesignSystem.Avalonia`) shares one version, the one in `package.json`, tagged `v<version>` when released. Each change that raises the version adds its lines under that version's heading (see CONTRIBUTING.md, Versions).

## 0.13.0-alpha

Parts for extensions of VS Code, in the npm package under `@vaporsoft-dev/design-system/vscode/`.

- **`vscode.css`** gives the names of this system the colours of the theme that is on, so a panel looks at home in every theme.
- **StateMark:** 改 (revised), 未 (not yet) and 無 (none) for a state that still changes, in the place where a Seal will stand. `.seal.state`, and `.lift` for the mark that makes room for the next one.
- **EditorBadge:** a word in a line of code, such as TODO, marked without moving a letter. Seven colours, four forms, square or soft corners, and `.mini` for a row in a list. `editor-badge.json` has the numbers for an editor that draws it itself.
- **`marks.woff`** holds 検, 改, 未 and 無 as an icon font for the status bar, and `marks.json` their characters.
- **Button:** `.btn.p.idle` is a main button with nothing to do, outlined and quiet.
- **KanjiSet** has 改, 未 and 無.
- **Kiwame**, the extension for VS Code, has its kanji 極 and its ProductMark. `kiwame.svg` and `kiwame.png` are its icons.

What you have to change: nothing.

## 0.12.2-alpha

- **Install commands that work:** the guide names the version of its package in every one, for WinUI 3 and npm as well. The WinUI 3 command had none, and NuGet refuses that while there are only alphas. The READMEs say `--prerelease` for the same reason.
- **The guide on the website** (`llms.txt` and `agent/`) is always that of the last released version, on npm and NuGet alike. It followed `main` before, so it could name a version that nobody could install yet.

## 0.12.1-alpha

- The packages, the guide and the index name the site's new address, `https://www.vaporsoft.dev/design-system/`. The old one at `vaporsoft-dev.github.io` forwards there, which a tool has to follow.

## 0.12.0-alpha

- **Section window (web):** leave room for the last navigation label at the right edge of the compact layout.

- **Avalonia Tray page:** `AppWindow.PageCornerRadius` and `VsWindowFrame.PageCornerRadius` can square the page join or round selected corners. Content and its background use the same contour. Other window looks and the default Tray appearance are unchanged.

- **ItemNavigator:** reaching the first or last item gently tints only the reached arrow, without drawing beside the count or adding a persistent keyboard outline. Keyboard focus remains visible; reduced motion, inventory changes, and repeated attempts at an endpoint do not animate.

- **CardPanel:** align both card edges at the display's physical pixel boundaries, so neither the final border nor its content is pushed past the grid. Preserve column/page placement and measure at the same widths.
- **Table (Avalonia):** keep all bound cells visible when rows are recycled during scrolling, sorting, filtering, or refresh. Reused rows no longer expose the private backing type name.
- **ItemNavigator (native):** add `SelectionInvoked` for hosts that persist user selection across a changing data context without treating programmatic count/index normalization as input.

## 0.11.0-alpha

A palette for themes of other programs: code editors, terminals and the like. The colours of code are part of it now, so code looks the same in an editor, on a page and in an app.

- **Two ramps:** ink has one now, `ink-50` to `ink-700`, with the same step numbers as carmine. Carmine has two more steps, `carmine-250` and `carmine-350`, and `blush` is the frame of a light theme.
- **Names by job:** eight more `code-` names, the sixteen `term-` colours of a terminal, and seven `theme-` names for the window. Each has a value for light and for dark, in CSS (`--term-red`) and in XAML (`Vs.Brush.TermRed`).
- **New colours for code:** carmine for the language, cool ink for strings, numbers and comments. They were green, blue, orange and violet. `CodeWindow`, `DataInspector`, `InlineCode`, `Command` and `Terminal` follow on the web, in Avalonia, WPF and WinUI 3.
- **`ref` in `tokens.json`** names the colour that another one points to. The build stops when the two differ, or when a word of code is hard to read on its ground.
- **ThemePalette** in Storybook shows the ramps and a theme made from the names.

What you have to change: nothing. The names `code-keyword`, `code-string`, `code-type`, `code-number`, `code-comment`, `code-func` and `code-ink` stay, with new values. If you want the old look, set them on your page.

## 0.10.0-alpha

- Item Navigator is a compact previous/next control with a one-based count for a finite collection. Inline and Framed looks share the regular 32-pixel controls and an accessible position. Use the same control in cards, detail headings and other surfaces on the web, Avalonia, WinUI and WPF.
- The Pin a version guide keeps the long, immutable CDN URLs on their own lines so the starter code fits comfortably without changing its links.

## 0.9.0-alpha

The parts that the app packages lacked, in Avalonia, WPF and WinUI 3 alike. Each works with the keys and says to a screen reader what it shows.

- **Dates and times:** `DateField` takes a day, a time, both or a range, typed or picked. `MonthCalendar` is the month by itself. The week starts and dates are written as on the person's computer.
- **`CommandPalette`:** every command in one list, searched by typing. Put it into `Palette` of `CommandField`: a click and the shortcut of the field open it.
- **`SearchSelect`:** a choice out of many, narrowed down by typing, also for several choices. It is the Combobox of the web.
- **`Table` selects several rows** (`Multiple`, `SelectedItems`), and people drag the edge of a header to change the width of its column, or double-click it to fit the texts.
- **Code and data:** `CodeWindow` with colours and line numbers, `Terminal` that any thread can write to, `DiffView` in one column or side by side with folding and the next change on F7, `DataInspector` for JSON with the path of each value. Only the lines in view are drawn.
- **Controls in place of snippets to paste:** `Badge`, `TagChip`, `Avatar`, `Callout`, `Banner`, `InlineMessage`, `Steps`, `Timeline`, `Skeleton` and `Loader`.
- **New fields and buttons:** `ShortcutRecorder` records keys, `PathField` has a Browse button, `UnitField` is a number with its unit, `HoldButton` wants to be held, and `ConfirmButton` asks in its own place.
- **`Drawer`** comes in from the right, **`HoverCard`** shows more about what the pointer or the keys are on, and `Toast.Show` can offer an action such as Undo.
- **Motion:** dialogs, drawers, messages and pages (`PageHost`) arrive and leave, and menus, lists and tips arrive with a short move. `Motion.IsReduced` stops all of it.

What you have to change: nothing. A `Table` lets people change the width of its columns now; `CanResize="False"` on a `Column` keeps one as it is.

## 0.8.0-alpha

The web parts that were only drawn now work, by mouse, by touch and by keyboard, and tell a screen reader what they are. The apps follow in 0.9.0-alpha.

- **They open:** Menu (with menus in it, checks and the other mouse button), Popover, Drawer, Tooltip, HoverCard, Toast and Notice, CommandPalette, and the menu of the Header on a phone. A button and the part after it are enough.
- **DatePicker** knows the calendar: the right days in every month, a range, limits, a list of times, and a text field that opens it and reads what is typed.
- **Forms send every control:** checkbox, radio, switch, select, slider, range, stepper, date, tags. Give it a `data-name`. All of them send `change`, and `vsValue` reads and sets them.
- **Sliders and steppers** have limits and steps. A stepper repeats while it is held.
- **Six drawings are components now:** Combobox (one or several out of a long list, also from a server), ShortcutRecorder, PathField, UnitField, HoldButton and ConfirmButton.
- **Table** sorts, chooses rows, and has columns people can drag wider.
- **Tabs** show their pages, and **TableOfContents** follows the page.
- **DiffView** folds what did not change and goes from change to change. **DataInspector** shows any value, folds it and copies a path. **CompareSlider** has keys. **TextArea** grows with its text and counts.
- **Fixed:** the pictures in full width Tabs were as big as the tab.
- **One rule for touch** in the notes: a control keeps its size, and on a page made for fingers the target around it is 44 px tall.

What you have to change:

| Before | Now |
| --- | --- |
| A `<div class="drw">` that you showed yourself | `<dialog class="drw">`. The `div` is still drawn, for pictures of it |
| A `<div class="cp7">` with a drawn cursor | `<dialog class="cp7">` with an `<input class="cp7-q">` |
| A NumberStepper above 100 went in steps of 50 | It goes in steps of 1; `data-step="50"` brings the old way back |
| The label of a `th[aria-sort]` was its text | The script puts it into a button |

## 0.7.1-alpha

- **New window keys in Chamber**, on the web, in Avalonia, WPF and WinUI 3. They were one solid and two empty boxes of 12 px that showed their signs only under the pointer. Now they are three filled squares of 20 px, each with its sign: carmine for close, grey for the others. They show hover, press, focus and a window that is not in use.
- **Chamber lines up:** the keys stand level with the bar beside them and over the icons of the pages, and pin, full screen and the like are as big as the icons beside them.
- **In the apps,** a `Sidebar` in Chamber stands on the same line as the open files below it.

## 0.7.0-alpha

Seven new windows take the place of the six chromes, on the web, in Avalonia, WPF and WinUI 3. Each is a whole window and not only a title bar, and all of them are made of the components of the system.

- **Lines** (Linux, tiling and light desktops): boxes drawn with one line, their names on the line, and a status line like that of a terminal.
- **Bench** (Linux, GNOME): one calm bar with the pages in its middle and one close key.
- **Tray** (Windows 11): a bar with a search field, and the page as a sheet beside its pages.
- **Chamber** (macOS): a side panel that floats inside the window and holds the window keys.
- **Rack** (Unity): a launcher flush with the left edge under a thin panel, with a mark for each open window of a place. It can show names.
- **Section** (our own): kanji, a big title and a numbered pager, as a section of vaporsoft.dev opens. The heading folds into the bar when the page scrolls.
- **Slide** (our own): the page between four crop marks, and one floating instrument with every control. It steps back to a line when nothing moves.
- **A small form for each**, below 560 px, which is also the one for a tool window.
- **The 21 parts are components now.** The pages, for example, are a Sidebar, a segmented control, Tabs or a Pager, whichever the window has for them. The windows keep no drawing of their own.
- **New styles** of components, for any page: Panel `sv-line`, Sidebar `sv-edge`, Tabs `sv-fill`, and `sv-float` for StatusBar and Toolbar. `StatusBar.Look` in the apps.
- **One set of window keys** in three shapes, square in each: flat, boxed (`sv-box`) and small (`sv-dot`).
- **New in the apps:** `Note`, `Keys` and `IsLauncherWide` of `AppWindow`, `ShowClose` and `Closed` of `ChromeTabs`, `Open` of `ChromeKey`, `Title` of `LoomProgress`. Pages and files can have a menu for the other mouse button.
- **The Window explorer** shows all windows around the same app, with the settings of each beside it, and its samples no longer overlap at 360 px. Kata has its own kanji again, and CRISPR has one.

What you have to change:

| Before | Now |
| --- | --- |
| `Look="Plate"`, `vc--plate`, `Vs.Window` | `Tray`, `vw--tray` with `vc--tray`, `Vs.Window` |
| `Look="Shoji"`, `vc--shoji`, `Vs.Window.Shoji` | `Chamber`, `vw--chamber`, `Vs.Window.Chamber` |
| `Look="Perch"`, `vc--perch`, `Vs.Window.Perch` | `Bench` or `Lines`, `vw--bench` or `vw--lines`, `Vs.Window.Bench` or `.Lines` |
| `Look="Selvedge"`, `vc--selvedge`, `Vs.Window.Selvedge` | `Rack`, `vw--rack`, `Vs.Window.Rack` |
| `Look="Studio"`, `vc--studio`, `Vs.Window.Studio` | `Section`, `vw--section`, `Vs.Window.Section` |
| `Look="Tool"`, `vc--tool`, `Vs.Window.Tool` | any window below 560 px, or `data-vw-small` on the web |
| `vs:PlateId` | `vs:DocumentId` |
| `vs:VsSpine` | gone: `VsWindowStage` lays out the whole window |

- **Web:** the frame has the class of its window as well as the bar, and the parts have the markup of their components (see ChromeParts). Copy a window from the explorer. The classes `vc-k`, `vc-tk`, `vc-find`, `vc-path`, `vc-view`, `vc-loom`, `vc-id`, `vc-brand` and `vw-foot` are gone.
- **Apps:** `System`, the default, is Tray on Windows, Chamber on macOS and Bench on Linux. Put the main pages in a `vs:ViewSwitcher`; a `Sidebar` still works in every window. `Mark` shows in Section only, and `Subtitle` is the heading in Chamber and Section.

## 0.6.0-alpha

New window chromes, and everything a title bar can hold as parts that fit all of them, on the web, in Avalonia, WPF and WinUI 3.

- **Four chromes** take the place of the Windows, macOS and GNOME looks: **Plate** for Windows, with cells split by hairlines and a carmine frame; **Shoji** for macOS, with three square lights and a side panel that runs up through the bar; **Perch** for Linux, with square plates and the pages in the middle; and **Selvedge**, a dark spine with the name of the app down it. **Studio** and **Tool** stay.
- **21 parts** for any chrome: app menu, back and forward, path, plate id, menu bar, tabs, view switcher, command field, read-only switch, other windows, loom progress, alerts, account, side panel, pin to top, full screen, roll up, snap layouts, status line, resize grip and crop marks (web only). On the web they are the classes of `ChromeParts`; in an app they are controls such as `vs:AppMenu` and `vs:LockSwitch` for the `Tools` of `vs:AppWindow`.
- When a bar gets narrow, the parts leave one by one and what they do moves under a **More** key.
- The window can **snap** to a half, a third or a quarter of its screen, **roll up** to its title bar and fold its **side panel** away, on all platforms.
- The **Window explorer** in Storybook shows every chrome with any parts, in every state, at any width and in both themes, alone or beside the others, and writes the code for the web, Avalonia, WPF and WinUI 3. It takes its chromes and parts from the lists that also draw the pages (`scripts/windows`), and a check fails when one is missing or can't be drawn.
- A chrome can change while the window shows. The title bar of the three app platforms is now one piece of code.

What you have to change:

- `Look="Windows"`, `Mac` and `Gnome` are now `Plate`, `Shoji` and `Perch`. The classes `vc--win`, `vc--mac` and `vc--gnome` are now `vc--plate`, `vc--shoji` and `vc--perch`, with new markup inside (see WindowChrome).
- `AppWindow.Tabs` is gone: put a `vs:ChromeTabs` in its `Tools`.
- **Avalonia:** `VsWindowFrame` has `Look` instead of the classes `mac`, `gnome`, `studio` and `tool`. `Brand` and `Tabs` are gone, `Tools` is a list, and `ActionRequested` gives a `VsWindowRequest` with the `Action`.
- **WPF:** the styles `Vs.Window.Mac` and `.Gnome` are now `Vs.Window.Shoji` and `.Perch`. `VsChrome.TitleContent` is `VsChrome.Menu`, `VsChrome.Tools` is a list, and `Tabs`, `PlateId`, `ShowBack`, `BackCommand` and `MainMenu` are parts in it. The `Vs.ChromeTab` styles are gone.
- **WinUI 3:** `VsTitleBar.Look` is a `WindowLook`, `Tools` is a list, `Brand` and `Tabs` are parts in it, and `ActionRequested` gives a `VsWindowRequest`. `VsChromeButton` and its styles are gone: use `vs:ChromeKey`.

## 0.5.1-alpha

Prepared 2026-12-24.

Storybook-only maintenance; the packaged component runtime and consumer APIs are unchanged. Window chrome and NFTY are out of scope.

- **File icons and lazy stories:** recover once on the same route when a changed live build marker and an actual retired same-origin hashed asset confirm a stale deployment. Ordinary, offline and same-build errors remain visible. Tabs already opened before this fix need one manual refresh.
- **Sidebar:** native, keyboard-accessible Expand all and Collapse all controls for the 13 categories and 53 nested branches, including compact and mobile layouts; current story, focus and search behavior are preserved.
- **Verification:** production Pages-subpath browser checks cover all nine File Icons pages, a deployment transition with ten-minute HTML caching, same-route manager and standalone recovery, negative retry guards and sidebar controls. Both checks run in CI.

## 0.5.0-alpha

Prepared 2026-12-24.

The existing latest stable framework pins were verified: Avalonia 12.2.2 and WinUI / Windows App SDK 2.7.2. Validation used .NET SDK 10.0.405. Window chrome, titlebars, window frames and drag behavior are excluded; the scoped adoption example is not an NFTY global theme migration.

- **RangeSlider:** Home and End, dragging and accessibility can reach exact bounds even when the last step is smaller; web API writes are ordered, limited to the bounds and rejected if non-finite.
- **SizeField:** the web fields preserve the last accepted size on an empty edit, round half pixels to nearest even and honor independent field limits without accumulating aspect-ratio rounding.
- **Inspector:** responsive property rails; the opt-in Avalonia read-only Detail theme and MetadataInspector recipe keep component context and exact selectable field names and values, including long text. The host supplies approved facts.
- **Gallery:** opt-in web batch selection separates keyboard focus from membership and skips filtered or disabled choices, while preserving ordinary single selection. The public sample export manifest reports success only after writing and closing; cancellation and failures do not claim success.
- **Avalonia adoption:** a compiled scoped RangeSlider example shows how to retain a Fluent host theme, without changing siblings or replacing global window resources.

## 0.4.0-alpha

The parts an app had to draw itself, for the web, Avalonia, WPF and WinUI 3. The names and properties are the same in the last three.

- **KeyCaps** (`Kbd` on the web) draws a shortcut from its text, `Ctrl Shift Z` or `Middle drag`, with icons for the mouse, the arrows and the special keys, and reads it out in words.
- **SearchField** works: its hint gives its place to a clear button, Esc clears, and its shortcut goes to the field from anywhere. On the web add the class `srch` to the field.
- **Dialog** asks a question or shows a form over the dimmed page and waits for the answer: `await Dialog.ConfirmAsync(…)` or `ShowAsync` in an app, `vsDialog.open(dialog)` on the web. Dialogs stack, keep the focus inside and give it back, scroll in a small window, and come in four widths. On the web the snippet is now a `<dialog>`.
- **Toolbar** holds its tools in groups that move to the next line together when the bar gets narrow. One group can stretch, another stands at the end, and the arrow keys go from button to button. `<vs:Toolbar>` with `<vs:ToolGroup>` in an app, `.tg` on the web.
- **PixelCanvas** shows a small picture pixel by pixel: zoom at the pointer, pan, a grid, a checkerboard or a plain backdrop, and layers. It tells the app which pixel is under the pointer and when a stroke starts, moves, ends or is cancelled. The new `editor` recipe draws on one.
- **Gallery** shows pictures in as many columns as fit. In an app only the tiles in view exist, so ten thousand are as fast as ten. The arrow keys go by the lines, and the chosen tile stays chosen when the width or the list changes.
- **CompareView** puts two sets of values side by side and finds what was changed, added and removed, whatever the order. A switch hides the rest.
- **TipPanel** takes a set or an own amount with a message, and lets no wrong amount out. **LockedContent** covers something with the reason and the way to open it, out of reach for keys and screen readers.
- **ChoiceCards** offers two to four choices as cards with a name and a sentence, and **PackageCard** shows what a package holds before it goes out, in pages that follow the width.
- **ViewFrame** goes around a 3D view: a drag turns the model, the wheel zooms at the pointer, buttons show its sides, and a turntable turns it by itself. It holds the angles, and your view draws them.
- **Reorder** lets people put the rows of a list, a tree or a table in another order: by dragging, by a grip, or with Alt+Up and Alt+Down. In an app it is `vs:Reorder.IsEnabled` on a list, a tree or a Table; on the web `data-reorder`. The tree of WinUI 3 has `CanReorderItems` of its own.
- Trees and split panes work on the web: opening, selecting and moving by mouse and keys.
- **Table** has a menu per row with `RowMenu`, a share bar behind the rows with `RowShare`, and columns that can be hidden with `IsVisible` or say how they first sort with `FirstSort`.
- **RangeSlider** has two ends on one track that never cross. A ramp of colours can show in its track, and in that of a plain slider with `vs:SliderTrack.Brush` or the class `track`.
- **SizeField** is a width and a height with a link that keeps their ratio, from 1 to 16,384.
- **ColorPicker** works: a square, a hue strip, a hex field, and colours to keep or take out. On the web its saved colours are now buttons.
- `Icons.Add("dice", "M4 4h16v16h-16Z")` adds an icon of your own to an app, which then works by its name like all others.
- 15 glyphs: `paint-bucket`, `line`, `rectangle`, `circle`, `triangle`, `checkerboard`, `key-space`, and the buttons and the wheel of the mouse from `mouse-left` to `mouse-scroll-down`.

New look: `TreeView` on all three, `GridSplitter` in Avalonia and WPF, and `PipsPager` in Avalonia and WinUI 3 have the look of the design system. To keep the old one, set `Theme` on the control in Avalonia, or `Style` in the other two. WinUI 3 has no splitter, so its package brings `vs:GridSplitter`.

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
