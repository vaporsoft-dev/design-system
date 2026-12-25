# Panel

The basic surface inside apps: panel fill, strong hairline, 4 px corners. The header is a 40 px mono capital row with up to three icon actions; the footer holds buttons, right-aligned. A collapsed panel shows its header only, with a chevron.

- **Use it for** a group of content with a title in an app.
- **Not for** a card that is a link; use FeatureCard or ProductCard.

## Styles

Add one class to `.pa`.

| Class | Look | Use |
| --- | --- | --- |
| `.pa` | A filled surface with a header row | The default |
| `.sv-line` | A box drawn with one line. Its name (`.pa-h`) stands on that line, and a note (`.pa-n`) on the line below | Terminal-like apps, dense tools |

`.on` on a line panel is the one you are in: its line turns to ink. The ground behind the name is the page; set `--pa-bg` when the panel stands on another.
