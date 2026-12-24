# TreeView

For repositories in Kata and project files in NFTY. Mono 12.5 px rows, 16 px indent per level, a chevron to expand, the fine-line folder and file glyphs, and an optional file type badge at the end. The selected row gets the tint and a carmine edge. Keyboard: arrows move, Right opens, Left closes.

- **Use it for** files, or other things inside things.
- **Not for** one level; use List.

## Behaviour

`js/vaporsoft.js` opens and closes folders and moves through the rows: Up, Down, Home and End, Right to open and Left to close or to go to the parent. Each row has its depth in `--d`, or in `aria-level`. The tree sends `vs:select` with `item`, and `vs:toggle` with `item` and `open`. For another order, see Reorder.

## In apps

The `TreeView` of Avalonia, WPF and WinUI 3 has this look. In Avalonia and WPF `vs:Icon.Lead` on a `TreeViewItem` is the icon before its text.
