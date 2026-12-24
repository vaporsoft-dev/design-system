# AppWindow

A picture of a whole app window: frame, title bar, something in it, status line. Every design shares the kanji mark, the type and the square corners.

- **Use it for** showing an app on a web page, in the window of its system.
- **Not for** the frame of a real app; use WindowChrome.

| Design | Class | Content shown |
| --- | --- | --- |
| Plate, for Windows | `vc--plate` | NFTY: nav with counts, library grid |
| Shoji, for macOS | `vc--shoji` | Kata: sidebar groups up through the bar, live sensor readouts |
| Perch, for Linux | `vc--perch` | CRISPR: pages in the bar, a boxed file list with type badges |
| Selvedge, our own | `vc--selvedge` with `vc--spine` | Akira: pages on the spine, a device list and a dense detail list |
| Studio, our own | `vc--studio` | Akira with tabs, plate id and crop marks |
| Tool palette | `vc--tool` | an inspector; dashed when it floats (`.float`) |
| Dialog | `vc--dlg` | a question with its answers |
| Terminal, Browser | `vc--term`, `vc--web` | a shell session, a page with its address bar |

`.un` on the frame shows a window that is not in use: the bar drops to the page ground, the glyphs go mute and the carmine goes grey. The chromes and their sizes are in WindowChrome, the parts of their bars in ChromeParts. Never mix chromes in one picture of one app.
