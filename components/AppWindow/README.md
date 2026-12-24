# AppWindow

Every desktop window shares the 仮 app mark, the type scale and the status bar. The title bar and its controls follow the platform, so each app feels native while still being Vaporsoft.

- **Use it for** showing an app on a web page, in the window of its system.
- **Not for** the frame of a real app; use WindowChrome.

| Design | Bar | Controls | Content shown |
| --- | --- | --- | --- |
| Windows 11 | 40 px caption on the band colour; app name in body type, document in mute | three 46 × 40 cells with bare 12 px glyphs; hover 8% ink, pressed 14%; Close carmine | NFTY: command bar, nav rail with counts, library grid |
| macOS | no separate bar: the 12 px square lights sit in the sidebar, the toolbar carries the title | carmine, amber and jade lights, glyphs on hover | Kata: sidebar groups, live sensor readouts |
| Linux (GNOME) | 46 px header bar, title and subtitle centred | back and menu plates; 24 px square control plates on a 7% ink wash | CRISPR: a boxed file list with type badges |
| Studio | 44 px panel bar with tabs and the document id | one framed group: pin, minimise, maximise, close | Akira: device list and a dense detail list |
| Tool | 28 px, mono capitals | collapse and close | an inspector palette |

Unfocused windows drop the bar to the page ground and the glyphs to mute; macOS lights become empty hairline squares. Never mix platform styles in one app.
