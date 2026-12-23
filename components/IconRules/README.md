# IconRules

The icons follow the same rules as the glyphs (see GlyphRules) and the document icon guidance from Apple and Microsoft: a sheet of paper with a folded corner, a simple centre image about half the size of the icon, a short label, and less detail at small sizes.

- **Three masters.** 64 for 48 px and up, 32 for 25 to 40 px (sheet, fold, glyph), 16 for 24 px and below (sheet, fold, a colour bar).
- **One glyph per type.** Every file type has its own centre glyph, drawn to the glyph rules from an honest idea of the format (a checkerboard for PNG, a join for SQL, a cassette for TGZ), never a logo. Families share colour, not glyphs. Source: `icons/src/file-glyphs.json`, built by `node scripts/icons/build-file-icons.mjs`.
- **Nine families**, one colour each, tuned twice: a deep tone on the light sheet and a bright tone on the dark sheet, both above 4.5:1.
- **Light and dark sets.** The sheet takes the panel colour of its theme (`#ffffff` or `#1a1b21`) and its hairline the strong line. Exports ship both sets.

Removed because they made the icon busy: the second sheet, the overlapping colour plane, the content preview, the kanji and loom square on the page, and the crease shadow.
