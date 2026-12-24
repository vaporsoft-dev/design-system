# Link

- **Use it for** going to another page or place.
- **Not for** an action that changes something; use Button.
- **Inline** (`.lnk`): carmine, underlined with a 1 px line offset 3 px; the line thickens on hover.
- **External**: add `↗` or the external glyph, and `rel="noopener"`.
- **Navigation** (`.navl`): soft until hovered; the current page gets `aria-current` and a 2 px carmine underline.
- **Back** (`.back`): a mono label with a left arrow, top-left of a sub-page.

## Styles

Add one class to `.lnk` or `.navl`.

| Class | Look | Use |
| --- | --- | --- |
| `.lnk` | Carmine text, 1 px underline that thickens on hover | Links in running text |
| `.sv-quiet` | Ink text on a hairline underline, carmine on hover | Dense prose, footers and tables, where many links would shout |
| `.sv-mono` | Mono capitals with a faint carmine underline | A call to more, such as All releases →, under a list or card |
| `.sv-mark` | Ink text on a carmine wash under the lower part; the wash fills on hover | One link that must be found in a paragraph |
| `.navl` | Soft until hovered; the current page takes a 2 px carmine underline | Site and section navigation |
| `.navl.sv-tick` | A 6 px carmine square before the current page | Navigation in a sidebar or a short vertical list |
| `.navl.sv-plate` | The current page on an ink plate; hover shows the band ground | Navigation on a toolbar or a band |
