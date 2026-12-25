# ChromeParts

The 21 parts of a window, one by one. None of them is a drawing of its own: each is made of components of the system, and none belongs to a window. Every window gives a part its place and one of its forms, so the pages are lines in the side panel of Tray, a segmented control in Bench and a numbered pager in Section.

- **Use it for** adding a feature to a window you already picked.
- **Not for** the window itself; use WindowChrome.
- **Try them** in the Window explorer beside this page: any parts, in any window, at any width, with the code to copy.

## Parts

| Part | Made of | Markup | Notes |
| --- | --- | --- | --- |
| App menu | Button, Menu | `btn sm g vc-app` with the name (`.vc-nm`) and a chevron, or an `ib2` | Takes the place of the name of the app. |
| Back and next | ButtonGroup | `<div class="vc-g" role="group">` with two `ib2`, or `bgroup sv-bar` | Disable the one that has nowhere to go. |
| Path | Breadcrumb | `<nav class="bc sv-quiet">`, or `bc` in mono | The last step has `aria-current="page"`. |
| Document number | Motifs | `<span class="idx">` | Goes first when the bar is narrow. |
| Pages | Sidebar, ButtonGroup, Tabs, Pager | `sb`, `sb sv-edge`, `seg`, `tabs sv-plate` or `pgr2-v` | The two to six main pages. |
| Open files | Tabs, Sidebar | `tabs`, `tabs sv-fill`, `sb`, `sb sv-edge` or a group of `ib2`; a plus for a new one | |
| Menu bar | Button, Menu | `<nav class="vc-menu" role="menubar">` with `.vc-mw` holding a `btn sm g` and a `mnu` | `<u>` marks the access key, underlined while the bar has focus. |
| Search | SearchField, Button | `srch sm`, an `ib2`, or a line of the side panel | A field where there is room for one. |
| Read-only | Button | `btn sm vc-lock` or `ib2 vc-lock`, with a `.vc-g-rest` and a `.vc-g-alt` icon and text | `aria-pressed="true"` means editing. |
| Other windows | Button, Badge, Menu | `.vc-mw` holding an `ib2` with a `.vc-n` count, and a `mnu at-end` | |
| Work under way | Loader, Progress | `lmeter`, `pbar`, `pbar sv-seg` or a `leader` | Set `--v` in percent, and `aria-valuenow`. |
| Alerts | Button, Badge | `ib2` with a bell and a `.vc-n`, a line of the side panel, or a word of the status line | Leave the count out at zero. |
| Account | Avatar | `ib2` with an `av5`, a line of the side panel, or a word of the status line | |
| Side panel | Button | `<button class="ib2" data-vw-panel aria-pressed="true">` | Shows and hides the `[data-vw-side]` element of the window (class `no-side` on `.vw`). |
| Pin to top, full screen, roll up | WindowChrome | `<button class="vc-b" data-act="pin">`, `full`, `fold` in the `.vc-ctl` | See WindowChrome for the glyphs. |
| Snap layouts | WindowChrome, Menu | `<div class="vc-mw">` holding `<button class="vc-b" data-act="snap" aria-haspopup="menu">` and `<div class="mnu vc-snap at-end" role="menu">` with one `<div>` a layout | Each place is a `<button role="menuitem" aria-label="Left half" style="--x:0;--y:0;--w:.5;--h:1">`, in shares of the screen. |
| Status | StatusBar | `sbar`, `sbar sv-float`, or `.vw-facts` with a `leader` for each fact | State left, facts right. |
| Resize grip | WindowChrome | `<span class="vw-grip" data-edge="se">` | |
| Crop marks | Motifs | `<span class="vw-crop crop" aria-hidden="true">` | Round the frame, or round the page in Slide. |
| More | Button, Menu | `<div class="vc-mw vc-more" hidden>` with an `ib2` and an empty `<div class="mnu at-end" role="menu">` | Put one in every bar that has parts. It shows itself and fills its menu when parts don't fit. |

The page above shows each part in each of its forms, and which windows use it.

## Behaviour (js/vaporsoft.js)

- A key with `aria-haspopup="menu"` in a `.vc-mw` opens the `mnu` after it. The arrow keys move through the menu, Escape closes it and gives the focus back.
- A place in the launcher of Rack (`.vc-mw.vc-fly`) shows its open windows while you point at it.
- `data-vw-panel` folds the side panel.
- A place in the snap menu sends `vs:window` with `detail.action` `snap` and `detail.zone` `{ x, y, w, h }`. With no host, a window with `data-vw-resize` takes that place in the page.
- The More key follows the width of the window, not of the screen. The pages lose their names first, then the parts leave one by one; the app menu, minimise, maximise and close always stay. In a small window that has no side panel, its pages and files stand under More as well.

## Avalonia, WPF and WinUI 3

Each part is a control for the `Tools` of `vs:AppWindow` (or of `vs:VsTitleBar`). They are the same on all three platforms, take the form that the window has for them, and go to their place by themselves.

| Part | Control |
| --- | --- |
| App menu | `<vs:AppMenu Menu="…"/>`, a `MenuFlyout` in Avalonia and WinUI 3, a `ContextMenu` in WPF |
| Back and next | `<vs:HistoryKeys CanGoBack="True"/>`, with the events `Back` and `Forward` |
| Path | `<vs:PathBar ItemsSource="…"/>`, or a `vs:ChromeKey` for each step |
| Document number | `<vs:DocumentId Text="VS-AK-01"/>` |
| Pages | `<vs:ViewSwitcher>` with a `vs:ChromeKey Icon="cpu" Text="Sensors"` for each page; `Count` is the number beside it. `Open` says how many windows of the page are open, for the marks in Rack, and `Menu` is a menu for the other mouse button |
| Open files | `<vs:ChromeTabs ShowAdd="True" ShowClose="True">` with a `vs:ChromeKey` for each document; `SelectedIndex`, `Selected`, `Added`, `Closed` |
| Menu bar | the `Menu` of the window |
| Search | `<vs:CommandField Text="Search" Hint="Ctrl K"/>` |
| Read-only | `<vs:LockSwitch IsEditing="False"/>` |
| Other windows | `<vs:WindowList/>`, which finds the windows of the app itself |
| Work under way | `<vs:LoomProgress Title="Exporting" Value="62"/>`, from 0 to 100 |
| Alerts, account | `<vs:AlertKey Count="3"/>`, `<vs:AccountKey Initials="CA"/>` |
| A key of your own | `<vs:ChromeKey Icon="settings" ToolTip.Tip="Settings"/>`; any other control works as well |
| Side panel, pin, full screen, roll up, snap layouts | `ShowPanelKey`, `ShowPin`, `ShowFullScreen`, `ShowCollapse` and `ShowSnap` of the window |
| Status, resize grip | the `StatusBar` of the window, `ShowGrip` of `VsWindowFrame` (`ResizeMode="CanResizeWithGrip"` in WPF) |
