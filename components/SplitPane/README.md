# SplitPane

Panes meet at a 7 px handle with a two-line grip. The handle turns carmine while dragged or focused; arrow keys move it 16 px, Home and End collapse a side. Remember each pane's size.

- **Use it for** two or three areas whose widths people change.
- **Not for** a fixed layout; use CSS grid.

## Behaviour

With `js/vaporsoft.js` the handle moves by mouse, finger and keys. The element sends `vs:split` with `at`, the width of the first pane in percent, and `vsSplit.set(el, 30)` sets it.

## In apps

The `GridSplitter` of Avalonia and WPF has this look, between columns and between rows. WinUI 3 has none of its own, so there it is `vs:GridSplitter`.
