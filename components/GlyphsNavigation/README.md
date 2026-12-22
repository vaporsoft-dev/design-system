# GlyphsNavigation

Moving through space and history: maps, routes, first and last, undo, zoom and fullscreen.

Drawn on the 24 grid to the glyph rules (see GlyphRules): 2 px padding, 1.5 stroke (2 at 16 px), square caps, mitred joins, 2 px gaps and square dots. Every glyph uses `currentColor`, so the light and dark sets are the same drawing in ink `#07080b` and paper `#f2ede6`.

Use it with `g24svg(name, size)`; components call `ic(name)`, which draws the same glyph at 16 px. Exported files: `icons/glyphs/light/<category>/<name>.svg`, `icons/glyphs/dark/...` and `icons/glyphs/current/...` (currentColor).
