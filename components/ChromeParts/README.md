# ChromeParts

The parts you can add to a title bar, one by one. None of them belongs to a chrome: each is drawn once and takes its size, ground and type from the chrome it stands in, so the studio dropdown, the pin and the crop marks work in Plate, Shoji, Perch, Selvedge, Studio and Tool alike.

- **Use it for** adding a feature to a title bar you already picked.
- **Not for** the bar and frame themselves; use WindowChrome.
- **Try them** in the Window explorer beside this page: any parts, in any chrome, at any width, with the code to copy.

## Parts

| Part | Markup | Notes |
| --- | --- | --- |
| App menu | `<div class="vc-mw">` holding `<button class="vc-brand" aria-haspopup="menu" aria-expanded="false">` (`.vc-seal`, `.vc-t`, a chevron with `.vc-cv`) and a `.mnu` | Replaces the seal and title. In Selvedge it goes at the top of the spine. |
| Back and forward | `<div class="vc-g">` with two `.vc-k` | Disable the one that has nowhere to go. |
| Path | `<nav class="vc-path" aria-label="Path">` with `<button class="vc-step">` and a chevron between the steps | The last step has `aria-current="page"`. The steps shorten before anything is cut. |
| Plate id | `<span class="vc-id">` | A document number. Goes first when the bar is narrow. |
| Menu bar | `<nav class="vc-menu" role="menubar">` with `.vc-mw` holding `<button class="vc-mi" role="menuitem" aria-haspopup="menu">` and a `.mnu` | `<u>` marks the access key, underlined while the bar has focus. |
| Tabs | `<nav class="vc-tabs" role="tablist">` with `<button class="vc-tab" role="tab" aria-selected>`, then `<button class="vc-add">` | Open documents. |
| View switcher | `<div class="vc-views" role="tablist">` with `<button class="vc-view" role="tab" aria-selected aria-label>` (icon and `<span>`) | Two to five main pages. The names hide before the icons do. |
| Command field | `<button class="vc-find">` with an icon, a `<span>` and a `.kbd`; or `<label class="vc-find">` with an `<input type="search">` | The button opens the command palette; the label is a field. |
| Read-only switch | `<button class="vc-tk" aria-pressed="false">` with a `.vc-g-rest` and a `.vc-g-alt` icon and text | Pressed means editing. |
| Other windows | `<div class="vc-mw">` holding `<button class="vc-tk" aria-haspopup="menu">` (icon, `.vc-n` count) and a `.mnu.at-end` | |
| Loom progress | `<span class="vc-loom" role="progressbar">` with `<i style="--v:.62">` and nine `<b>`, then the text | `--v` runs from 0 to 1. The squares fill one after the other. |
| Alerts | `<button class="vc-k" aria-label="Alerts, 3 new">` with a bell and `<span class="vc-n">` | Leave the count out at zero. |
| Account | `<button class="vc-k vc-acct" aria-label="Account">` with `<i>` | Two letters, or a square picture. |
| Side panel | `<button class="vc-k" data-vw-panel aria-pressed="true">` | Shows and hides the `[data-vw-side]` element of the window (class `.no-side` on `.vw`). |
| Pin to top, full screen, roll up | `<button class="vc-b" data-act="pin">`, `full`, `fold` in the `.vc-ctl` | See WindowChrome for the glyphs. |
| Snap layouts | `<div class="vc-mw">` holding `<button class="vc-b" data-act="snap" aria-haspopup="menu">` and `<div class="mnu vc-snap at-end" role="menu">` with one `<div>` a layout | Each place is a `<button role="menuitem" aria-label="Left half" style="--x:0;--y:0;--w:.5;--h:1">`, in shares of the screen. |
| More | `<div class="vc-mw vc-more" hidden>` with a `.vc-k` and an empty `<div class="mnu at-end" role="menu">` | Put it before the `.vc-ctl` in every bar that has parts. It shows itself and fills its menu when parts don't fit. |
| Status line | `<footer class="vw-foot">` after the body | State left (`.ok`), facts right (`.r`). |
| Resize grip | `<span class="vw-grip" data-edge="se">` | |
| Crop marks | `<span class="vw-crop" aria-hidden="true">` as the first child of `.vw` | Two corners outside the frame, for a window on a page. |

## Where they go

From left to right: app menu, back and forward, path, plate id, menu bar, tabs, view switcher, command field, loom progress, read-only switch, other windows, alerts, account, side panel, More, then the caption keys (snap, pin, full screen, roll up, minimise, maximise, close). Put a `.vc-drag` between the groups, so there is always a place to grab the window.

- **Shoji** keeps the three lights and the side panel key in its `.vc-lead`; pin, full screen, roll up and snap stand in a second `.vc-ctl` at the end.
- **Perch** puts the view switcher (or the name) in the middle, with a `.vc-drag` on both sides.
- **Selvedge** has a spine (`<div class="vc vc--spine">` before the header) for the app menu, views, loom progress, alerts, side panel and account.

## Behaviour (js/vaporsoft.js)

- A key with `aria-haspopup="menu"` in a `.vc-mw` opens the `.mnu` after it. The arrow keys move through the menu, Escape closes it and gives the focus back.
- `data-vw-panel` folds the side panel.
- A place in the snap menu sends `vs:window` with `detail.action` `snap` and `detail.zone` `{ x, y, w, h }`. With no host, a window with `data-vw-resize` takes that place in the page.
- The More key follows the width of the window, not of the screen. Parts leave in this order: subtitle, account, plate id, loom progress, menu bar, alerts, snap, full screen, roll up, other windows, side panel, tabs, command field, path, read-only switch, view switcher, back and forward, pin. The app menu, the drag region, minimise, maximise and close always stay.

## Avalonia, WPF and WinUI 3

Each part is a control for the `Tools` of `vs:AppWindow` (or of `vs:VsTitleBar`). They are the same on all three platforms, take the looks of the chrome they stand in, and go to their place by themselves.

| Part | Control |
| --- | --- |
| App menu | `<vs:AppMenu Menu="…"/>`, a `MenuFlyout` in Avalonia and WinUI 3, a `ContextMenu` in WPF |
| Back and forward | `<vs:HistoryKeys CanGoBack="True"/>`, with the events `Back` and `Forward` |
| Path | `<vs:PathBar ItemsSource="…"/>`, or a `vs:ChromeKey` for each step |
| Plate id | `<vs:PlateId Text="VS-AK-01"/>` |
| Menu bar | the `Menu` of the window |
| Tabs | `<vs:ChromeTabs ShowAdd="True">` with a `vs:ChromeKey` for each document; `SelectedIndex`, `Selected`, `Added` |
| View switcher | `<vs:ViewSwitcher>` with a `vs:ChromeKey Icon="cpu" Text="Sensors"` for each page |
| Command field | `<vs:CommandField Hint="Ctrl K"/>` |
| Read-only switch | `<vs:LockSwitch IsEditing="False"/>` |
| Other windows | `<vs:WindowList/>`, which finds the windows of the app itself |
| Loom progress | `<vs:LoomProgress Value="62"/>`, from 0 to 100 |
| Alerts, account | `<vs:AlertKey Count="3"/>`, `<vs:AccountKey Initials="CA"/>` |
| A key of your own | `<vs:ChromeKey Icon="settings" ToolTip.Tip="Settings"/>`; any other control works as well |
| Side panel, pin, full screen, roll up, snap layouts | `ShowPanelKey`, `ShowPin`, `ShowFullScreen`, `ShowCollapse` and `ShowSnap` of the window |
| Status line, resize grip | the `StatusBar` of the window, `ShowGrip` of `VsWindowFrame` (`ResizeMode="CanResizeWithGrip"` in WPF) |
