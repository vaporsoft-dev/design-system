# WindowChrome

Everything you need to draw your own window: the frame, a title bar with a drag region, the brand block, a menu bar, tabs, a search or command field, tool keys, square caption keys for every action, resize edges and a corner grip. It also covers the focused, unfocused, maximised, full screen and disabled states. It builds on the window chrome in AppWindow (`.vw`, `.vc`), so the five platform styles (Windows, macOS square lights, GNOME, Studio, Tool) keep working with every new part.

- **Use it for** the title bar and frame of a real desktop app.
- **Not for** a picture of a window on a page; use AppWindow.

Use it for desktop-style windows inside a page, for the real window of an Electron, Tauri or WebView2 app, and as the HTML source of the Avalonia, WinUI 3 and WPF chrome (below). Every corner is square and every window control is a square cell; never circles.

## Parts

| Part | Markup | Notes |
| --- | --- | --- |
| Frame | `<div class="vw">` | Closed on all sides. A 2 px carmine rule marks the window in use. |
| Shell frame | `.vw.vw--shell` | The frame is the whole host window: it fills its parent, has no shadow, and its edges sit just inside. Its bar is the OS drag region. |
| Title bar | `<header class="vc">` | Add a platform class for another style: `.vc--win`, `.vc--mac`, `.vc--gnome`, `.vc--studio`, `.vc--tool`. |
| Drag region | `<span class="vc-drag"></span>` | Fills the free space in the bar. Put one wherever the bar needs a grab area; two round a centred field. |
| Brand block | `<button class="vc-brand">` holding `.vc-seal` and `.vc-t` | The app mark and name as one button: the app menu, or home. |
| Seal, title, subtitle | `.vc-seal` (kanji), `.vc-t`, `.vc-s` | The subtitle truncates first. |
| Separator | `<span class="vc-sep" aria-hidden="true">` | A 1 × 18 px rule between groups. |
| Menu bar | `<nav class="vc-menu" role="menubar">` with `<button class="vc-mi" role="menuitem" aria-haspopup="menu" aria-expanded="false">` | Wrap an open item and its `.mnu` (Menu component) in `<div class="vc-mw">` and set `aria-expanded="true"`. `<u>` marks the access key, underlined while the bar has focus. Hidden under 640 px: let the brand open the menu there. |
| Tabs | `<nav class="vc-tabs" role="tablist">` with `<button class="vc-tab" role="tab" aria-selected>`, then `<button class="vc-add">` | The strip scrolls sideways when it outgrows the bar. Studio, Terminal and Browser bars keep their own tab look. |
| Search or command field | `<label class="vc-find">` with an icon, `<input type="search">` and a `.kbd`; or `<button class="vc-find">` with a `<span>` to open the command palette | Folds to a square icon key under 640 px. |
| Tool keys | `<button class="vc-k" aria-label="…">` with a 24-grid icon | 28 px square; `aria-pressed="true"` turns it carmine. |
| Caption keys | `<div class="vc-ctl">` holding `<button class="vc-b" data-act="…" aria-label="…">` | Always last in the bar (first on macOS). |
| Body, status line | `.vw-body`, `.vw-foot` | As in AppWindow. |
| Resize edges | `<div class="vw-edges" aria-hidden="true">` with eight `<i data-edge>`: `n ne e se s sw w nw` | Invisible hit areas with resize cursors; they reach 3 px outside an in-page frame. `.vw-edges.show` hatches them for docs and debugging. |
| Corner grip | `<span class="vw-grip" data-edge="se" aria-hidden="true">` with the grip SVG | Optional; drawn in mute. |

### Caption keys

| `data-act` | Label | Toggled label | Glyphs (12 px) |
| --- | --- | --- | --- |
| `min` | Minimise | | `M2 6.5h8` |
| `max` | Maximise | Restore | `.vc-g-rest` `M2.5 2.5h7v7h-7z`, `.vc-g-alt` `M4.5 2.5h5v5M2.5 4.5h5v5h-5z` |
| `full` | Full screen | Exit full screen | `.vc-g-rest` `M2 5V2h3M7 2h3v3M10 7v3H7M5 10H2V7`, `.vc-g-alt` `M4.5 1.5v3h-3M7.5 1.5v3h3M10.5 7.5h-3v3M1.5 7.5h3v3` |
| `pin` | Keep on top | (`aria-pressed="true"`, carmine) | `M4 1.5h4M5 1.5v4L3 7.5h6L7 5.5v-4M6 7.5v3.5` |
| `fold` | Collapse | Expand (`aria-expanded`) | `.vc-g-rest` `M3 4.5l3 3 3-3`, `.vc-g-alt` `M3 7.5l3-3 3 3` |
| `close` | Close | | `M2.5 2.5l7 7M9.5 2.5l-7 7` |

A key that toggles holds both glyphs, and the frame's state class shows the right one. Close turns carmine on hover. A key with `disabled` (or `aria-disabled="true"`) goes to the line colour and takes no pointer. Keys are real buttons, so Tab reaches them and Enter or Space presses them.

### States (classes on `.vw`)

| Class | Look |
| --- | --- |
| (none) | Focused: carmine rule, full ink. |
| `.un` | Unfocused: the bar drops to the page ground, glyphs and menus to mute, the rule to grey. |
| `.is-max` | Maximised: the Restore glyph shows; edges and grip switch off. In a shell the border goes. |
| `.is-full` | Full screen: no border or shadow, the Exit glyph shows, Maximise hides, edges and grip switch off. |
| `.is-min` | In a page, only the bar stays (minimise and collapse). |
| `.is-dragging` | Lifted while it is moved or resized. |

## Behaviour (js/vaporsoft.js, "Window chrome kit")

| Attribute or event | What it does |
| --- | --- |
| `data-vw-drag` on `.vw` | The title bar's free space moves the window in the page. A title bar with `tabindex="0"` also moves by arrow keys, 8 px a step, 32 px with Shift. |
| `data-vw-resize` on `.vw` | The edges and grip resize the window in the page. Give it a size. |
| Double-click on the title bar | Maximise or Restore, when the frame has a `max` key and isn't full screen. |
| `vs:window` (CustomEvent from `.vw`, bubbles, cancelable) | Sent by every caption key. `detail.action` is `minimise`, `maximise`, `restore`, `close`, `pin`, `fullscreen` or `collapse`; `detail.frame` and `detail.button` are the elements. The edges and grip send `resize` with `detail.edge`. Call `preventDefault()` to act on a real window instead of the page's own response. |
| `vs:window-state` (dispatch it on the frame) | Tells the chrome the real state: `detail` is `{ maximised, fullscreen, focused, minimised }`, any of them. It sets the classes and the keys' labels (Maximise or Restore, Full screen or Exit full screen, Collapse or Expand). |

With no host, the page answers each action itself: minimise and collapse fold the window to its bar, maximise toggles `.is-max`, close hides the body (click to reopen), pin toggles `aria-pressed`, and full screen uses the browser's Fullscreen API on the window (on the whole page for `.vw--shell`). Clicking a window brings it forward among its siblings.

## Web

```html
<div class="vw" data-vw-drag data-vw-resize style="width:640px;height:400px">
  <header class="vc">
    <button class="vc-brand" type="button" aria-label="App menu"><span class="vc-seal" lang="ja" aria-hidden="true">仮</span><span class="vc-t">Kata</span></button>
    <span class="vc-drag"></span>
    <div class="vc-ctl">…<button class="vc-b" type="button" data-act="close" aria-label="Close">…</button></div>
  </header>
  <div class="vw-body">…</div>
  <div class="vw-edges" aria-hidden="true"><i data-edge="n"></i>…<i data-edge="nw"></i></div>
</div>
```

## Electron, Tauri and WebView2

Make the window frameless, put a `.vw.vw--shell` frame as the only child of `<body>` (with `html, body { height: 100% }`), and wire the events:

```js
// Electron (the preload exposes ipcRenderer as window.win)
const frame = document.querySelector('.vw--shell');
frame.addEventListener('vs:window', (e) => { e.preventDefault(); window.win.send('window', e.detail.action, e.detail.edge); });
window.win.on('state', (s) => frame.dispatchEvent(new CustomEvent('vs:window-state', { detail: s })));
// main: win.minimize(), win.isMaximized() ? win.unmaximize() : win.maximize(), win.close(),
//       win.setAlwaysOnTop(!win.isAlwaysOnTop()), win.setFullScreen(!win.isFullScreen());
//       send 'state' on maximize, unmaximize, enter-full-screen, leave-full-screen, focus and blur.

// Tauri 2 (startResizeDragging needs the core:window:allow-start-resize-dragging permission)
import { getCurrentWindow } from '@tauri-apps/api/window';
const w = getCurrentWindow();
const EDGE = { n: 'North', ne: 'NorthEast', e: 'East', se: 'SouthEast', s: 'South', sw: 'SouthWest', w: 'West', nw: 'NorthWest' };
frame.addEventListener('vs:window', async (e) => {
  e.preventDefault();
  const a = e.detail.action;
  if (a === 'minimise') w.minimize();
  if (a === 'maximise' || a === 'restore') w.toggleMaximize();
  if (a === 'close') w.close();
  if (a === 'fullscreen') w.setFullscreen(!(await w.isFullscreen()));
  if (a === 'resize') w.startResizeDragging(EDGE[e.detail.edge]);
});
```

The shell's bar has `app-region: drag`, and every button, link, field, label, tab and menu item in it has `no-drag`, so Electron and WebView2 move the window natively. Add `.vc-nodrag` to anything else in the bar that must take clicks. Tauri uses `data-tauri-drag-region` instead, which only works on the element that carries it: put it on the `.vc`, its seal and title, and each `.vc-drag`.

## Avalonia

`VsWindowFrame` (namespace `Vaporsoft`, in the Avalonia package) is the same chrome as a templated control, and `VsChrome.Attach` wires it to a real window, the way Nfty's WindowFrame and ChromeWiring do.

```xml
<Application.Styles>
  <FluentTheme/>
  <StyleInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Controls.axaml"/>
  <StyleInclude Source="avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Chrome.axaml"/>
</Application.Styles>

<Window xmlns:vs="clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Avalonia" WindowDecorations="None">
  <vs:VsWindowFrame Title="Kata" Subtitle="sensors" Mark="仮" ShowFullScreen="True" DrivesWindow="True">
    <vs:VsWindowFrame.Menu>
      <StackPanel Orientation="Horizontal"><Button Classes="vs-mi" Content="File"/><Button Classes="vs-mi" Content="View"/></StackPanel>
    </vs:VsWindowFrame.Menu>
    <vs:VsWindowFrame.Center><TextBox Classes="iw vs-find" PlaceholderText="Search"/></vs:VsWindowFrame.Center>
    <!-- the window's content -->
  </vs:VsWindowFrame>
</Window>
```

`DrivesWindow="True"` wires the frame to its window; or call `VsChrome.Attach(this, Frame)` from code (dispose the result to unwire). The wiring turns the decorations off, moves the window from the bar (not in full screen), resizes it from the edges and grip, toggles maximise on a double-click, runs the caption keys, takes F11 for full screen, and keeps `IsActive`, `IsMaximised`, `IsFullScreen` and `IsPinned` in step with the window.

- Slots: `Brand` (replaces the seal and title), `Menu`, `Tabs`, `Center` (centred in the drag area), `Tools`, `Footer`, and the content.
- Keys: `ShowMinimise`, `ShowMaximise` and `ShowClose` (on by default), `ShowPin`, `ShowFullScreen`, `ShowCollapse`; `ShowGrip` and `EdgeResize`.
- Events: `DragRequested`, `ResizeRequested(WindowEdge, …)` and `ActionRequested(VsWindowAction)`. Or bind `ActionCommand` in a view model and call `VsChrome.Attach(window, frame, captionKeys: false)`.
- Styles: `Classes="mac"`, `"gnome"`, `"studio"` or `"tool"`. States are pseudo-classes: `:inactive`, `:max`, `:full`, `:pinned`, `:collapsed`.
- Parts for the slots: `Button.vs-brand` with `ContentControl.vs-seal`, `Button.vs-mi`, `Button.vs-k`, `Border.vs-sep`, `TextBox.iw.vs-find` and `TabStrip.vs-tabs`.

## WinUI 3

`VsTitleBar` (namespace `Vaporsoft`, in `platforms/xaml/winui`) is the bar as a templated control, and `VsChrome.Attach` wires it to a real window with the Windows App SDK's own windowing APIs (1.4 or later; compiled against 2.7.2). Merge `Vaporsoft.Chrome.xaml` after the Theme, Tokens and Glyphs dictionaries and compile `VsTitleBar.cs`, `VsChromeButton.cs` and `VsChrome.cs` with the app.

```xml
<Window xmlns:vs="using:Vaporsoft">
  <Grid>
    <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition/></Grid.RowDefinitions>
    <vs:VsTitleBar x:Name="TitleBar" Title="Akira" Subtitle="VS-AK-01" Mark="彰" Look="Studio" ShowPin="True" ShowFullScreen="True">
      <vs:VsTitleBar.Tabs>
        <StackPanel Orientation="Horizontal">
          <RadioButton Style="{StaticResource Vs.Chrome.Studio.Tab}" GroupName="Docs" Content="SENSORS" IsChecked="True"/>
          <RadioButton Style="{StaticResource Vs.Chrome.Studio.Tab}" GroupName="Docs" Content="FANS"/>
        </StackPanel>
      </vs:VsTitleBar.Tabs>
      <vs:VsTitleBar.Tools>
        <vs:VsChromeButton Style="{StaticResource Vs.Chrome.Studio.ToolKey}" Glyph="{ThemeResource Vs.Glyph.bell}" AutomationProperties.Name="Notifications"/>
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

What `Attach` does:

- Turns on `AppWindow.TitleBar.ExtendsContentIntoTitleBar` and hides the system caption buttons with `OverlappedPresenter.SetBorderAndTitleBar(true, false)`: the border, its resize edges and the window shadow stay native. It also asks Windows 11 for square corners (`DWMWA_WINDOW_CORNER_PREFERENCE`); pass `squareCorners: false` to keep the system's.
- Marks regions with `InputNonClientPointerSource`: the bar is the `Caption` region (move, double-click to maximise, right-click system menu, Aero Snap), the slots and the other keys are `Passthrough`, and the minimise, maximise and close keys are the `Minimize`, `Maximize` and `Close` regions, so Windows 11 shows snap layouts on the maximise key and Windows runs those clicks itself. Their hover and press come back through the source's pointer events and the keys draw them. The regions follow every layout pass and DPI change, and are put back when Windows resets them.
- Keeps `IsActive` (`Window.Activated`), `IsMaximised` and `IsFullScreen` (`AppWindow.Changed`) and `IsPinned` (`OverlappedPresenter.IsAlwaysOnTop`) in step with the window.
- Runs the keys: full screen swaps to `AppWindowPresenterKind.FullScreen` and back (also F11 while the bar has the key), pin toggles always-on-top, collapse folds the window to its bar. Keys pressed from the keyboard run through the same code.
- `VsChrome.Attach(this, TitleBar, VsCaptionKeys.Xaml)` makes every key a plain XAML button that the wiring runs, with no snap layouts.

Properties and parts:

- Looks: `Look="Windows"` (default), `"Mac"`, `"Gnome"`, `"Studio"`, `"Tool"`. Each is its own template (`WindowsTemplate` … `ToolTemplate`, set by the default style), so a look can be restyled on its own. The Mac look has the three plates only; the Tool look has collapse and close only. The GNOME look adds the back plate (`ShowBack`, `BackRequested`) and the main menu plate (`ShowMainMenu`, `MainMenuFlyout`).
- `Title`, `Subtitle` (the plate id in Studio), `Mark` (the seal's kanji; empty hides it).
- Slots: `Brand` (replaces the seal and title), `Menu`, `Tabs`, `Center` (centred in the drag area), `Tools`.
- Keys: `ShowMinimise`, `ShowMaximise` and `ShowClose` (on by default), `ShowPin`, `ShowFullScreen`, `ShowCollapse`. `ActionRequested` reports each press as a `VsWindowAction`.
- States, as visual state groups in every template: `ActiveStates` (`Active`, `Inactive`), `WindowStates` (`Restored`, `Maximised`, `FullScreen`), `PinStates` (`Unpinned`, `Pinned`; carmine only while the window is in use), `CollapseStates` (`Expanded`, `Collapsed`) and `KeyGroupStates` (`KeysIdle`, `KeysHover`, for the macOS glyphs).
- Parts for the slots: `VsChromeButton` with `Vs.Chrome.Brand`, `Vs.Chrome.MenuItem`, `Vs.Chrome.ToolKey` (`IsOn` turns it carmine) and `Vs.Chrome.Find`; `ContentControl` with `Vs.Chrome.Seal`; `Rectangle` with `Vs.Chrome.Separator`; `RadioButton` with `Vs.Chrome.Tab`. Each has a `Vs.Chrome.Studio.*` twin for the ink bar. Chrome buttons in the slots go mute with the window, like the keys.

WinUI can't be compiled or rendered off Windows. `npm run check` checks the XAML (`scripts/xaml/check-winui.mjs`: well-formed, every resource key, template binding and state resolves) and CI compiles the C# against the Windows App SDK (`dotnet build scripts/xaml/winuicheck`).

## WPF

`Vaporsoft.Chrome.xaml` has a window style for each of the five looks, built on `System.Windows.Shell.WindowChrome`, so moving, double-click maximise, snapping and edge resizing stay native. Merge it after the colours and tokens and give the window one of the styles:

| Style | Look | Caption height |
| --- | --- | --- |
| `Vs.Window` | Windows: alt bar, seal, title and subtitle, 46 px caption keys, close turns carmine | 36 |
| `Vs.Window.Mac` | macOS: three 13 px square plates at the left (close carmine, minimise ink, zoom), glyphs while the pointer is on them, seal and title centred | 36 |
| `Vs.Window.Gnome` | GNOME: header bar with back and menu plates, title over subtitle in the middle, one square key cluster | 46 |
| `Vs.Window.Studio` | Vaporsoft Studio: ink bar in both themes, carmine seal, display title in capitals, plate id, tabs, 28 px key cells, pin shown | 42 |
| `Vs.Window.Tool` | Tool palette: well bar, grip, mono title in capitals, collapse and close | 26 |

```xml
<ResourceDictionary Source="pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Vaporsoft.Chrome.xaml"/>

<Window Style="{StaticResource Vs.Window}" Title="Kata"
        xmlns:vs="clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Wpf"
        vs:VsChrome.Subtitle="sensors" vs:VsChrome.ShowPin="True" vs:VsChrome.ShowFullScreen="True">
  <vs:VsChrome.TitleContent><Menu>…</Menu></vs:VsChrome.TitleContent>

<Window Style="{StaticResource Vs.Window.Studio}" Title="Akira" vs:VsChrome.Mark="彰" vs:VsChrome.PlateId="VS-AK-01">
  <vs:VsChrome.Tabs>
    <StackPanel Orientation="Horizontal">
      <RadioButton Style="{StaticResource Vs.ChromeTab.Studio}" Content="Sensors" Tag="1" IsChecked="True"/>
      <RadioButton Style="{StaticResource Vs.ChromeTab.Studio}" Content="Fans" Tag="2"/>
    </StackPanel>
  </vs:VsChrome.Tabs>

<Window Style="{StaticResource Vs.Window.Gnome}" Title="CRISPR" vs:VsChrome.Subtitle="studio · 4 assets"
        vs:VsChrome.ShowBack="True" vs:VsChrome.BackCommand="{Binding GoBack}">
  <vs:VsChrome.MainMenu><ContextMenu><MenuItem Header="Preferences"/></ContextMenu></vs:VsChrome.MainMenu>
```

- Commands (bound on the window by the styles): `VsChrome.MinimiseCommand`, `MaximiseCommand`, `CloseCommand`, `PinCommand`, `FullScreenCommand` (F11), `CollapseCommand` and `MainMenuCommand`.
- Slots: `vs:VsChrome.Mark` (the seal; empty hides it), `Subtitle`, `TitleContent` (a menu bar or tabs after the title), `Tools` (keys before the caption keys), and for Studio `PlateId` and `Tabs`, for GNOME `ShowBack`, `BackCommand` and `MainMenu` (a ContextMenu; the menu plate shows when it is set). Anything you put in a slot takes clicks (`WindowChrome.IsHitTestVisibleInChrome`).
- Keys: `ShowPin`, `ShowFullScreen`, `ShowCollapse` (off by default), `ShowMinimise`, `ShowMaximise` (on). Studio turns pin on and Tool turns collapse on and minimise and maximise off; set them on the window to change that. Maximise also hides for `ResizeMode="NoResize"`; `CanResizeWithGrip` draws the corner grip.
- States: unfocused (`IsActive`), maximised (`WindowState`), full screen (`vs:VsChrome.IsFullScreen`), collapsed (`vs:VsChrome.IsCollapsed`) and pinned (`Topmost`) all show, as on the web.
- Parts: `Vs.ChromeTab` (square tabs for `TitleContent`) and `Vs.ChromeTab.Studio` (for `Tabs`) are RadioButton styles; `Vs.ChromePlate` is the GNOME plate for app keys in `Tools`; `Vs.Chrome.Seal` is the seal as a ContentControl. `vs:VsChrome.BarTemplate` takes your own bar in the same frame.
- WPF text has no letter spacing, so the Studio and Tool capitals sit a little tighter than on the web. The Studio crop marks sit outside the frame on the web and are left out of a real window, as in Avalonia.

## Rules

- Caption keys come last in the bar (first on macOS), in this order: pin, full screen, collapse, minimise, maximise, close.
- Leave a drag region in every bar. Never fill a bar with controls edge to edge.
- Never mix platform styles in one app.
- At phone widths the menu bar hides and the field folds to a key; keep the bar to what fits.
- Loading only the CSS parts: the `window-chrome` part (with `app-window`) holds the frame, bar, brand, keys and edges. The menu bar, tabs, field, tool keys, separator and grip rules are only in the full `vaporsoft.css`.
