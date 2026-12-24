# WindowChrome

The title bar and frame of a window of your own. There are six chromes. Each is a look of its own, and none of them owns a feature: what you can add to a bar (app menu, path, tabs, views, read-only switch, pin and the rest) is in ChromeParts and fits all six.

- **Use it for** the title bar and frame of a real desktop app.
- **Not for** a picture of a window on a page; use AppWindow.
- **Try them** in the Window explorer: every chrome with any parts, in every state, with the code to copy.

Use it for desktop-style windows inside a page, for the real window of an Electron, Tauri or WebView2 app, and as the HTML source of the Avalonia, WPF and WinUI 3 chrome (below). Every corner is square and every window key is a square cell; never circles.

## Chromes

| Chrome | Class on the `.vc` | For | Bar | What marks the window in use |
| --- | --- | --- | --- | --- |
| Plate | `vc--plate` | Windows | 36 px. Cells split by hairlines, the mark flush in the corner, 46 px caption keys | a carmine line round the frame |
| Shoji | `vc--shoji` | macOS | 52 px. The side panel runs up through the bar and holds three square lights: close, minimise, zoom | a 2 px carmine line on top |
| Perch | `vc--perch` | Linux | 48 px, no line under it. Pages in the middle, square plates, Close the one solid plate | Close in full ink |
| Selvedge | `vc--selvedge`, after a `vc--spine` | our own | 36 px, beside a 46 px dark spine with the mark, the name and the pages | the carmine bar and a carmine corner |
| Studio | `vc--studio` | our own | 42 px, ink in both themes, display type | the carmine hairline and seal |
| Tool | `vc--tool` | palettes | 26 px, mono capitals, a grip, collapse and close | full ink |

Pick one for the whole app; an app that runs on all three systems can switch between Plate, Shoji and Perch. Tool goes with any of them.

## Parts

| Part | Markup | Notes |
| --- | --- | --- |
| Frame | `<div class="vw">` | Closed on all sides. |
| Shell frame | `.vw.vw--shell` | The frame is the whole host window: it fills its parent, has no shadow, and its edges sit just inside. Its bar is the OS drag region. |
| Title bar | `<header class="vc vc--plate">` | With the class of its chrome. |
| Lead (Shoji) | `<div class="vc-lead">` first in the bar, holding the `.vc-ctl` with close, minimise and maximise, and a `.vc-drag` | As wide as the side panel: set `--vw-side` on the frame (190 px). |
| Spine (Selvedge) | `<div class="vc vc--spine">` before the header, with the seal or app menu and `<span class="vc-nm"><span>Name</span></span>` | The name hides when the window is too low for it. |
| Side panel | `[data-vw-side]` in the `.vw-body` | `.no-side` on the frame folds it away. |
| Drag region | `<span class="vc-drag"></span>` | Fills the free space in the bar. Put one wherever the bar needs a grab area; two round a centred field. |
| Seal, title, subtitle | `.vc-seal` (kanji), `.vc-t`, `.vc-s` | The subtitle shortens first. Shoji and Perch stack them in a `.vc-mid`. |
| Caption keys | `<div class="vc-ctl">` holding `<button class="vc-b" data-act="…" aria-label="…">` | Always last in the bar (in the lead for Shoji). |
| Body, status line | `.vw-body`, `.vw-foot` | |
| Resize edges | `<div class="vw-edges" aria-hidden="true">` with eight `<i data-edge>`: `n ne e se s sw w nw` | Invisible hit areas with resize cursors; they reach 3 px outside an in-page frame. `.vw-edges.show` hatches them for docs and debugging. |
| Corner grip, crop marks | `.vw-grip`, `.vw-crop` | See ChromeParts. |

### Caption keys

| `data-act` | Label | Toggled label | Glyphs (12 px) |
| --- | --- | --- | --- |
| `min` | Minimise | | `M2 6.5h8` |
| `max` | Maximise | Restore | `.vc-g-rest` `M2.5 2.5h7v7h-7z`, `.vc-g-alt` `M4.5 2.5h5v5M2.5 4.5h5v5h-5z` |
| `full` | Full screen | Exit full screen | `.vc-g-rest` `M2 5V2h3M7 2h3v3M10 7v3H7M5 10H2V7`, `.vc-g-alt` `M4.5 1.5v3h-3M7.5 1.5v3h3M10.5 7.5h-3v3M1.5 7.5h3v3` |
| `pin` | Keep on top | (`aria-pressed="true"`, carmine) | `M4 1.5h4M5 1.5v4L3 7.5h6L7 5.5v-4M6 7.5v3.5` |
| `fold` | Collapse | Expand (`aria-expanded`) | `.vc-g-rest` `M3 4.5l3 3 3-3`, `.vc-g-alt` `M3 7.5l3-3 3 3` |
| `snap` | Snap layouts | | `M1.5 2.5h4v7h-4zM7.5 2.5h3v2.5h-3zM7.5 7h3v2.5h-3z` |
| `close` | Close | | `M2.5 2.5l7 7M9.5 2.5l-7 7` |

A key that toggles holds both glyphs, and the frame's state class shows the right one. Close turns carmine on hover. A key with `disabled` (or `aria-disabled="true"`) goes to the line colour and takes no pointer. Keys are real buttons, so Tab reaches them and Enter or Space presses them.

### States (classes on `.vw`)

| Class | Look |
| --- | --- |
| (none) | In use: carmine and full ink. |
| `.un` | Not in use: the bar drops to the page ground, glyphs and menus to mute, the carmine to grey. |
| `.no-side` | The side panel is folded away. |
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
| `vs:window` (CustomEvent from `.vw`, bubbles, cancelable) | Sent by every caption key. `detail.action` is `minimise`, `maximise`, `restore`, `close`, `pin`, `fullscreen`, `collapse` or `snap` (with `detail.zone`, the place as shares of the screen: `{ x, y, w, h }`); `detail.frame` and `detail.button` are the elements. The edges and grip send `resize` with `detail.edge`. Call `preventDefault()` to act on a real window instead of the page's own response. |
| `vs:window-state` (dispatch it on the frame) | Tells the chrome the real state: `detail` is `{ maximised, fullscreen, focused, minimised }`, any of them. It sets the classes and the keys' labels (Maximise or Restore, Full screen or Exit full screen, Collapse or Expand). |

The keys of the parts (menus, side panel, snap places, More) are in ChromeParts.

With no host, the page answers each action itself: minimise and collapse fold the window to its bar, maximise toggles `.is-max`, close hides the body (click to reopen), pin toggles `aria-pressed`, and full screen uses the browser's Fullscreen API on the window (on the whole page for `.vw--shell`). Clicking a window brings it forward among its siblings.

## Web

```html
<div class="vw" data-vw-drag data-vw-resize style="width:640px;height:400px">
  <header class="vc vc--plate">
    <span class="vc-seal" lang="ja" aria-hidden="true">仮</span><span class="vc-t">Kata</span>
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
//       for 'snap': win.setBounds of the zone in screen.getDisplayMatching(win.getBounds()).workArea;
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

The shell's bar (and the spine of Selvedge) has `app-region: drag`, and every button, link, field, label, tab and menu item in it has `no-drag`, so Electron and WebView2 move the window natively. Add `.vc-nodrag` to anything else in the bar that must take clicks. Tauri uses `data-tauri-drag-region` instead, which only works on the element that carries it: put it on the `.vc`, its seal and title, and each `.vc-drag`.

## Avalonia, WPF and WinUI 3

`vs:AppWindow` is a window with all of this. Its properties have the same names on the three platforms:

```xml
<vs:AppWindow Title="Akira" Subtitle="cpu.package" Mark="彰" Look="Plate" ShowPin="True" ShowSnap="True" ShowPanelKey="True">
  <vs:AppWindow.Tools>
    <vs:AppMenu Menu="…"/>
    <vs:HistoryKeys CanGoBack="True"/>
    <vs:LockSwitch/>
    <vs:AlertKey Count="3"/>
  </vs:AppWindow.Tools>
  …
</vs:AppWindow>
```

| Property | What it does |
| --- | --- |
| `Look` | `Plate`, `Shoji`, `Perch`, `Selvedge`, `Studio` or `Tool`. `System`, the default, is Plate on Windows, Shoji on macOS and Perch on Linux. It can change while the window shows. |
| `Title`, `Subtitle`, `Mark` | The name, a second text and the kanji on the seal. |
| `Menu` | A menu bar. |
| `Tools` | The parts of ChromeParts and controls of your own. Write them in any order: the chrome knows where each part goes. |
| `ShowPin`, `ShowFullScreen`, `ShowCollapse`, `ShowSnap`, `ShowPanelKey` | The keys that are not there by themselves. |
| `Sidebar`, `SidebarWidth`, `IsSidebarOpen` | The side panel. In Shoji it runs up through the bar. |
| `StatusBar` | The status line. |

The bar is a control of its own, `vs:VsTitleBar`, drawn by the same code on all three (`platforms/xaml/shared`). It reports with `ActionRequested` what a key asks for (`Minimise`, `Maximise`, `Restore`, `Close`, `Pin`, `FullScreen`, `Collapse`, or `Snap` with its `Zone`) and shows the state it is given in `IsActive`, `IsMaximised`, `IsFullScreen`, `IsPinned` and `IsCollapsed`. When it gets narrow, its parts move under a More key.

For a window that is no `AppWindow`:

- **Avalonia:** put a `vs:VsWindowFrame` in it, with the properties above and `Center` and `Footer`, and set `DrivesWindow="True"`, or call `VsChrome.Attach(window, frame)`. It turns the system decorations off, moves the window by the bar, resizes it from the edges and `ShowGrip`, and runs the keys. A view model takes the keys with `ActionCommand`; pass `captionKeys: false` then.
- **WPF:** give it the style `Vs.Window` (Plate), `Vs.Window.Shoji`, `.Perch`, `.Selvedge`, `.Studio` or `.Tool`, and set the properties above on `vs:VsChrome`: `vs:VsChrome.Subtitle="sensors"`, `<vs:VsChrome.Tools>`. Moving, double-click, snapping and edge resizing stay the system's own (`System.Windows.Shell.WindowChrome`). The keys run commands of `VsChrome`, such as `VsChrome.PinCommand`, so a menu can run them too.
- **WinUI 3:** put a `vs:VsTitleBar` in the first row and call `VsChrome.Attach(window, bar)` after `InitializeComponent()`. The bar becomes the drag region, and the minimise, maximise and close keys become Windows' own, so Windows 11 shows its snap layouts on Maximise. For Selvedge use `AppWindow`: only there the spine has a place.

Crop marks are for a picture of a window, so a real window has none. WPF can't space letters, so names stand closer there.

## Rules

- Caption keys come last in the bar (first in Shoji), in this order: snap, pin, full screen, collapse, minimise, maximise, close.
- Leave a drag region in every bar. Never fill a bar with controls edge to edge.
- One chrome for all windows of an app, plus Tool for its palettes.
- A bar with parts has a More key (ChromeParts), so nothing is cut when the window is narrow.
- Loading only the CSS parts: `window-chrome` holds the frame, the chromes and the caption keys, `chrome-parts` the parts.
