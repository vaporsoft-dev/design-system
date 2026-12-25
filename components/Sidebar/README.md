# Sidebar

240 px on the band colour. Mono capital section headings; 32 px items with a glyph, a label and an optional count. The current item lifts onto the panel with a carmine edge. Folded, the sidebar becomes a 52 px rail of glyphs with tooltips.

- **Use it for** the main navigation of an app or of docs.
- **Not for** two to six views of one thing; use Tabs.

## Styles

Add one class to `.sb`.

| Class | Look | Use |
| --- | --- | --- |
| `.sb` | 240 px on the band colour | The default |
| `.rail` | 52 px of glyphs, a line under the current one | A folded sidebar |
| `.sv-edge` | A rail flush with its side: the place you are in opens into the page, and the edge of an item shows its open windows | The launcher of an app with several windows |

`data-open` on an item of `.sv-edge` is the number of its open windows, 1 to 3: the mark on its edge splits in that many. `.wide` shows the names. Give each item a `title`, and its name in a `<span>`.
