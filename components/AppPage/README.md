# AppPage

The whole screen of an app: pages in a sidebar, one page beside it, and state at the bottom. The page has a head and sections below each other, with the right spaces.

- **Use it for** every screen of an app.
- **Not for** a page of a site; use Header, SectionHead and Footer.

| Class | What it is |
| --- | --- |
| `app` | The screen, as high as the window. Holds a Sidebar, one `app-page` and a StatusBar; the last is optional, and so is a window title bar (`vc`) before them. |
| `app-page` | The page. It scrolls by itself. |
| `app-head` | The head: `app-id`, an `h1` and `app-act`. |
| `app-id` | The line above the title: a kanji in `b`, the number in `i`, then the path. |
| `app-act` | The actions of the page, at the end of the title line. |
| `app-sec` | A section: an `h2` with its number in `i`, an `app-box`, and a `p` for a note. |
| `app-cols` | A list, and the details of the selected row in 280 px beside it. |
| `app-mid` | One thing in the middle: an EmptyState or a form. |
| `app-form` | A small form of its own, 320 px wide: an `h1`, fields and one button. |
| `app-box` | A box of rows with a line between them: SettingsRow, or any content. |

Under 720 px the sidebar becomes a row above the page. Give the kanji `aria-hidden="true"`.
