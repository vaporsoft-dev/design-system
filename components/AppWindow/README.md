# AppWindow

A picture of a whole app window: frame, title bar, side panel, page and status line. All seven windows are around the same app, so what differs is the window.

- **Use it for** showing an app on a web page, in the window of its system.
- **Not for** the frame of a real app; use WindowChrome.

| Window | Class of the frame | Feels like |
| --- | --- | --- |
| Lines | `vw--lines` | Linux, a tiling desktop or a terminal: boxes drawn with one line, their names on the line |
| Bench | `vw--bench` | Linux, GNOME: one calm bar, the pages in its middle, one close key |
| Tray | `vw--tray` | Windows 11: a bar with a search field, and the page as a sheet beside its pages |
| Chamber | `vw--chamber` | macOS: a side panel that floats inside the window and holds the window keys |
| Rack | `vw--rack` | Unity: a launcher flush with the left edge, under a thin panel |
| Section | `vw--section` | our own: opens like a section of vaporsoft.dev, with a big title and a numbered pager |
| Slide | `vw--slide` | our own: the page between four crop marks, and one instrument bar over it |
| Dialog | `vw--dlg` with `vc--dlg` | a question with its answers |
| Terminal, Browser | `vc--term`, `vc--web` | a shell session, a page with its address bar |

Each of the seven has a small form (`.is-small`, below 560 px), which is also the one for a tool window. `.un` on the frame shows a window that is not in use: its marks go grey and its page stays as it is. The windows and their settings are in WindowChrome, their parts in ChromeParts. Never mix windows in one picture of one app.
