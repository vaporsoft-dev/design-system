# WindowChrome

The window of an app of your own. There are seven. Each lays out the same components in its own way: the frame, the title bar, the side panel and what stands round the page. What you can put in one (app menu, pages, open files, path, search, read-only and the rest) is in ChromeParts, and every part fits all seven.

- **Use it for** the window of a real desktop app.
- **Not for** a picture of a window on a page; use AppWindow.
- **Try them** in the Window explorer: every window with any parts, in every state and at any width, with the code to copy.

Use it for desktop-style windows inside a page, for the real window of an Electron, Tauri or WebView2 app, and as the HTML source of the Avalonia, WPF and WinUI 3 windows (below).

## The windows

| Window | Class of the frame | For | How it is laid out | Its own settings |
| --- | --- | --- | --- | --- |
| Lines | `vw--lines` | Linux, tiling and light desktops | Boxes drawn with one line, each with its name on the line; mono type and a status line with the name of the app | `vw--tiled`: no window keys |
| Bench | `vw--bench` | Linux, GNOME | One 48 px bar, the pages in its middle, one boxed close key; the status floats in the corner | the keys to minimise and maximise |
| Tray | `vw--tray` | Windows 11 | A 48 px bar with a search field; the page is a sheet, its pages stand down the left | |
| Chamber | `vw--chamber` | macOS | A side panel floats inside the window and holds three filled window keys; tools in one group | |
| Rack | `vw--rack` | Unity | A 52 px launcher flush with the left edge, under a 36 px panel; a mark on the edge for each open window of a place | `vw--wide`: names in the launcher |
| Section | `vw--section` | our own | Kanji, a big title and one ink line, as a section of vaporsoft.dev opens; the pages are a numbered pager at the right | `is-scrolled`: the heading is folded into the bar |
| Slide | `vw--slide` | our own | The page between four crop marks, and one floating instrument with every control | `is-idle`: the instrument is a line |

Pick one for the whole app. An app that runs on all three systems can switch between Tray, Chamber and Bench.

**Small.** Below 560 px a window takes its small form (`.is-small`): Bench puts its pages at the foot, Tray keeps only their icons, Section turns its pager into a row. `data-vw-small` on the frame keeps the small form at any width, for a tool window; `data-vw-small="off"` keeps the full one.

## Parts of the frame

Copy a window from the explorer or from `snippet.html`: the order of the elements is that of the window.

| Part | Markup | Notes |
| --- | --- | --- |
| Frame | `<div class="vw vw--tray">` | Closed on all sides. The class picks the window. |
| Shell frame | `.vw.vw--shell` | The frame is the whole host window: it fills its parent, has no shadow, and its edges sit just inside. Its bar is the OS drag region. |
| Title bar | `<header class="vc vc--tray">` | With the class of its window. |
| Drag region | `<span class="vc-drag"></span>` | Fills the free space in the bar. Put one wherever the bar needs a grab area; two round something in the middle. |
| Name | `<span class="vc-nm">nft<b>y</b></span>` | The name as the product marks write it. An app menu takes its place. |
| Window keys | `<div class="vc-ctl">` holding `<button class="vc-b" data-act="…" aria-label="…">` | One set in three shapes: flat, `.sv-box` (Bench) and `.sv-dot` (Chamber), square in each. With `sv-dot` they are three filled squares of 20 px, each with its sign: carmine for close, grey for the others, and all grey in a window that is not in use. |
| Side panel | `<aside class="vw-side" data-vw-side>` | `.no-side` on the frame folds it away. In Chamber it holds a second bar, `.vc-lead`, with the window keys. |
| Page | `<main class="vw-page">` with rows (`.vw-tabs`, `.vw-row`) and `<div class="vw-body">` | `.vw-body` is your page, and scrolls. |
| Heading (Section) | `<div class="vw-head">` with a `sh` | It folds into the bar while the page is scrolled. |
| Status | `sbar` | A StatusBar, floating in Bench (`sv-float`). |
| Resize edges | `<div class="vw-edges" aria-hidden="true">` with eight `<i data-edge>`: `n ne e se s sw w nw` | Invisible hit areas with resize cursors; they reach 3 px outside an in-page frame. `.vw-edges.show` hatches them for docs and debugging. |
| Corner grip, crop marks | `.vw-grip`, `.vw-crop` | See ChromeParts. |

### Window keys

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
| `.un` | Not in use: everything round the page goes grey, the page stays as it is. |
| `.is-small` | The small form. js/vaporsoft.js sets it by the width of the window. |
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
| `vs:window` (CustomEvent from `.vw`, bubbles, cancelable) | Sent by every window key. `detail.action` is `minimise`, `maximise`, `restore`, `close`, `pin`, `fullscreen`, `collapse` or `snap` (with `detail.zone`, the place as shares of the screen: `{ x, y, w, h }`); `detail.frame` and `detail.button` are the elements. The edges and grip send `resize` with `detail.edge`. Call `preventDefault()` to act on a real window instead of the page's own response. |
| `vs:window-state` (dispatch it on the frame) | Tells the chrome the real state: `detail` is `{ maximised, fullscreen, focused, minimised }`, any of them. It sets the classes and the keys' labels (Maximise or Restore, Full screen or Exit full screen, Collapse or Expand). |

The keys of the parts (menus, side panel, snap places, More) are in ChromeParts.

The heading of Section folds away and comes back with the scroll of `.vw-body`, and the instrument of Slide steps back to a line when nothing moves for 4 seconds.

With no host, the page answers each action itself: minimise and collapse fold the window to its bar, maximise toggles `.is-max`, close hides the body (click to reopen), pin toggles `aria-pressed`, and full screen uses the browser's Fullscreen API on the window (on the whole page for `.vw--shell`). Clicking a window brings it forward among its siblings.

## Web

```html
<div class="vw vw--tray" data-vw-drag data-vw-resize style="width:960px;height:600px">
  <header class="vc vc--tray">
    <span class="vc-nm">kat<b>a</b></span>
    <span class="vc-drag"></span>
    <div class="vc-ctl">…<button class="vc-b" type="button" data-act="close" aria-label="Close">…</button></div>
  </header>
  <aside class="vw-side" data-vw-side><nav class="sb" aria-label="Pages">…</nav></aside>
  <main class="vw-page"><div class="vw-body">…</div></main>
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

The shell's bar has `app-region: drag`, and every button, link, field, label, tab and menu item in it has `no-drag`, so Electron and WebView2 move the window natively. Add `.vc-nodrag` to anything else in the bar that must take clicks. Tauri uses `data-tauri-drag-region` instead, which only works on the element that carries it: put it on the `.vc`, its name, and each `.vc-drag`.

## Avalonia, WPF and WinUI 3

`vs:AppWindow` is a window with all of this. Its properties have the same names on the three platforms:

```xml
<vs:AppWindow Title="Akira" Subtitle="CPU package" Note="Once a second" Mark="彰" Look="Tray" ShowPin="True" ShowSnap="True" ShowPanelKey="True">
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
| `Look` | `Lines`, `Bench`, `Tray`, `Chamber`, `Rack`, `Section` or `Slide`. `System`, the default, is Tray on Windows, Chamber on macOS and Bench on Linux. It can change while the window shows. |
| `Title`, `Subtitle`, `Note`, `Mark` | The name of the app, the page or document, a sentence about it (Chamber and Section show it), and the kanji of the app (Section). |
| `Keys` | The window keys: `Auto` (close alone in Bench, all three elsewhere), `All`, `Close`, or `None` for a tiling desktop. |
| `IsLauncherWide` | Names in the launcher of Rack. |
| `Menu` | A menu bar. |
| `Tools` | The parts of ChromeParts and controls of your own. Write them in any order: the window knows where each part goes, in its bar, its side panel or beside the page. |
| `ShowPin`, `ShowFullScreen`, `ShowCollapse`, `ShowSnap`, `ShowPanelKey` | The keys that are not there by themselves. |
| `Sidebar`, `SidebarWidth`, `IsSidebarOpen` | A Sidebar of your own in the side panel, for an app with more places than pages. For two to six pages use a `ViewSwitcher` in `Tools`: every window has its own way to show it. |
| `StatusBar` | The status line. The window gives it its form (`StatusBar.Look`). |

The windows are drawn by the same code on all three (`platforms/xaml/shared`): `VsWindowStage` lays out the window from the plans in `ChromeLook.cs`, and `vs:VsTitleBar` gives each part to its row. The bar reports with `ActionRequested` what a key asks for (`Minimise`, `Maximise`, `Restore`, `Close`, `Pin`, `FullScreen`, `Collapse`, or `Snap` with its `Zone`) and shows the state it is given in `IsActive`, `IsMaximised`, `IsFullScreen`, `IsPinned` and `IsCollapsed`. Below 560 px a window takes its small form, and what has no room moves under a More key.

For a window that is no `AppWindow`:

- **Avalonia:** put a `vs:VsWindowFrame` in it, with the properties above and `Center` and `Footer`, and set `DrivesWindow="True"`, or call `VsChrome.Attach(window, frame)`. It turns the system decorations off, moves the window by the bar, resizes it from the edges and `ShowGrip`, and runs the keys. A view model takes the keys with `ActionCommand`; pass `captionKeys: false` then.
- **WPF:** give it the style `Vs.Window` (Tray), `Vs.Window.Lines`, `.Bench`, `.Chamber`, `.Rack`, `.Section` or `.Slide`, and set the properties above on `vs:VsChrome`: `vs:VsChrome.Subtitle="sensors"`, `<vs:VsChrome.Tools>`. Moving, double-click, snapping and edge resizing stay the system's own (`System.Windows.Shell.WindowChrome`). The keys run commands of `VsChrome`, such as `VsChrome.PinCommand`, so a menu can run them too.
- **WinUI 3:** put a `vs:VsTitleBar` in the first row and call `VsChrome.Attach(window, bar)` after `InitializeComponent()`. The bar becomes the drag region, and the minimise, maximise and close keys become Windows' own, so Windows 11 shows its snap layouts on Maximise. A bar alone holds every part in one row; use `AppWindow` for the whole layout.

WPF can't space letters, so names stand closer there.

## Rules

- Window keys stand last in the bar (first in Chamber and Rack), in this order: snap, pin, full screen, collapse, minimise, maximise, close.
- Leave a drag region in every bar. Never fill a bar with controls edge to edge.
- One look for all windows of an app. A palette is the same window in its small form.
- A bar with parts has a More key (ChromeParts), so nothing is cut when the window is narrow.
- Loading only the CSS parts: `window-chrome` holds the frame, the windows and the window keys, `chrome-parts` the parts; they need the components that the parts are made of.
