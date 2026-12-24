# RepoBadge

Repository badges follow the shields.io shape (a label half and a value half) drawn in the clean room's hand: mono text, square corners, no gradients.

- **Use it for** the head of a README on GitHub.
- **Not for** the pages of an app or a site; use Badge.

| Style | Shape | Use |
| --- | --- | --- |
| `flat` | 20 px, label on the well, value on its state colour | READMEs, the default |
| `flat-square` | 20 px, both halves filled, label in ink | dense badge rows |
| `for-the-badge` | 28 px, spaced capitals, glyph in the label | hero sections and release pages |
| `outline` | 20 px, hairline in the state colour, no fill | beside headings in docs |
| `social` | GitHub's star, fork and watch pair: a button and a count | repository headers |

Value colours carry meaning: jade passing or healthy (coverage 90% and up), amber 70–89%, carmine failing, cobalt for versions and downloads, violet for package feeds, slate for facts like the licence. In Markdown, serve them from shields.io with `style=flat-square`, `labelColor=0D0E12` and the hex of the state.

## Styles

Each style is one class on `.shd`; the value colour (`s-ok`, `s-co` and so on) is a second. The social pair is `.ghs`. See the table above for each style's use.

| Class | Look | Use |
| --- | --- | --- |
| `.shd.flat` | Label on the well, value on its state colour | READMEs, the default |
| `.shd.fsq` | Both halves filled | Dense badge rows |
| `.shd.ftb` | 28 px, spaced capitals | Hero sections |
| `.shd.otl` | Hairline in the state colour | Beside headings in docs |
| `.ghs` | Button and count | Repository headers |
