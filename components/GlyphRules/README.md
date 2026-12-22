# GlyphRules

The glyph rules come from reading six icon guides side by side (Apple's Human Interface Guidelines, Microsoft Fluent 2, GNOME's Adwaita, IBM Carbon, Lucide and Tabler) and keeping what they agree on, in clean-room form. The full text is in `ICONS.md`.

| Rule | Value |
| --- | --- |
| Canvas | 24 × 24, 2 px padding, live area 20 × 20 |
| Stroke | 1.5 at 20 and 24 px, 2 at 16 px (renders about 1.3 px, the weight of 13 px text) |
| Caps and joins | square caps, mitred joins |
| Corners | square; arcs only where the object is round |
| Keylines | circle r 9, square 16, portrait 14 × 18, landscape 18 × 14 |
| Gaps | at least 2 px edge to edge |
| Angles | 0, 45, 90, then steps of 15° |
| Dots | filled 2 × 2 squares, never round dots; nodes are 4 × 4 squares |
| Colour | `currentColor`: ink on light, paper on dark, carmine for the one thing that matters |

**Checks before a glyph ships.** Blur it beside the circle and the square: the same darkness. At 16 px every gap still opens. Shared parts (the page, the folder, the user, the node, the arrowhead) are reused, never redrawn. Names say what the glyph shows.
