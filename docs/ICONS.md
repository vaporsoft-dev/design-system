# Vaporsoft icon rules

How every Vaporsoft glyph and icon is drawn. Written after reading the icon guides of Apple (Human Interface Guidelines, document icons), Microsoft (Fluent 2, Windows 11 iconography), GNOME (Adwaita symbolic icons), IBM (Carbon UI icons), Lucide and Tabler. Where those guides agree, we follow them. Where they differ, the clean room decides.

## What the guides agree on

1. **One canvas, one stroke, one corner rule.** Every set picks a single grid and stroke width and never mixes them inside an icon or across the set (Lucide, Tabler, IBM, GNOME).
2. **Padding is part of the grid.** Nothing touches the canvas edge: 1 to 2 px of the 24 grid is kept clear (Lucide 1 px, IBM 2 px of 32).
3. **Gaps are at least the stroke width.** Two elements never sit closer than 2 px edge to edge (Lucide, Tabler); a 2 px circle must fit in every inner gap.
4. **Equal weight, not equal size.** A circle, a square and a busy glyph look equally dark when blurred; asymmetric glyphs are centred optically, not by their box (Apple, Lucide).
5. **Front view only.** No perspective, no 3D, no shading in interface glyphs (IBM, GNOME, Apple).
6. **One idea per icon.** Don't repeat shared context, drop detail before you add it, and test at the smallest size (GNOME, Apple).
7. **Snap to the grid.** Points, arc centres and arrow tips sit on whole pixels; diagonals run at 45° or multiples of 15° (IBM, Lucide).
8. **Monochrome first.** Glyphs are one colour (`currentColor`); colour is added by the interface, never baked in (GNOME, Fluent, Apple).
9. **Document icons are paper.** A sheet with a folded corner, a simple centre image at about half the canvas, an optional short label, less detail at small sizes (Apple, Windows).
10. **Modifiers go bottom right.** A badge that adds a state sits in the lower right quadrant (Fluent, Windows).

## The Vaporsoft glyph grid

| Rule | Value |
| --- | --- |
| Canvas | 24 × 24, exported at 16, 20, 24, 32 |
| Padding | 2 px all round: the live area is 20 × 20 (2 to 22) |
| Stroke | 1.5 at 24 and 20, 2 at 16 (so it renders about 1.3 px and matches 13 to 14 px text) |
| Caps and joins | square caps, mitred joins: the clean-room line |
| Corners | square. Arcs only where the object is round (a clock, a coin, a lens) |
| Keylines | circle r 9 (3 to 21), square 16 (4 to 20), portrait 14 × 18 (5 to 19, 3 to 21), landscape 18 × 14 |
| Gaps | at least 2 px edge to edge, so at least 3.5 px centre to centre |
| Angles | 0, 45, 90, and multiples of 15° when the object needs it |
| Dots | a filled 2 × 2 square, never a round dot: the loom square in miniature |
| Nodes | git nodes, share points and route stops are 4 × 4 squares |
| Fill | none, except a dot or one solid detail (record, battery level, selected pane) |
| Colour | `currentColor` only. Ink on paper, paper on ink. Carmine only for the one thing that matters |

### Checks before a glyph ships

- Blur it beside the circle and square keylines: same darkness.
- At 16 px, every gap still opens and nothing fills in.
- No coordinate outside 2 to 22 except where a stroke cap must reach.
- Same object, same drawing: the page, folder, user, node and arrowhead are shared parts, never redrawn.
- Name it for what it shows (`trend-up`, not `revenue`).

## File icons

| Rule | Value |
| --- | --- |
| Grid | 64, with a 32 master and a 16 master |
| Sheet | 40 × 56 (x 12 to 52, y 4 to 60), square corners, 1 px hairline, paper fill |
| Fold | 12 px, solid family colour, no crease shadow |
| Centre image | the family glyph from the glyph set, 24 px, in the family colour, centred on the sheet |
| Label | extension in mono caps, family colour, 4 characters or fewer, under the glyph |
| 32 master | sheet, fold, 14 px glyph, no label |
| 16 master | sheet, fold, a 6 × 4 colour bar; no glyph |
| Colour | nine families, each tuned twice: a deep tone for light and a bright tone for dark |

Removed from the last version because they made the icon busy: the back sheet, the overlapping colour plane, the content preview, the kanji and loom square on the page, the crease shadow.

## Folders, places and apps

- **Folder**: a back plate with a tab and a front panel, both flat; the front is the family tone, the back 20% darker. An emblem glyph sits centred on the front in paper. No sheet inside, no crop marks, no shadows. Open and empty states change the front panel only.
- **Place**: a folder in ink with its emblem, or for a drive a flat device front.
- **App**: one master per product: ink plate, product kanji in paper, the carmine 3 px square at the lower right. macOS uses the 80% plate with 22% corners, Windows a full square with 4% corners, Linux a 90% plate with 10% corners. Nothing else changes between platforms.

## Light and dark

Every icon ships twice. Glyphs: ink `#07080b` on light, paper `#f2ede6` on dark. File, folder and app icons: the sheet takes the theme's panel colour, the hairline its strong line, and each family colour has a dark-theme tone with the same contrast against the dark sheet.
