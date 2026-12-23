# FileIconsSystem

System files in graphite (`#3f4250` on light, `#b4b7c4` on dark), family kanji 系..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/sys/<ext>.svg` and `icons/files/dark/sys/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.cache` | a bolt: kept for speed |
| `.tmp` | an hourglass: for now only |
| `.bak` | a turn back in time |
| `.dmp` | memory poured out: a module and an arrow |
| `.pdb` | debug symbols: a bug |
| `.lnk` | a shortcut arrow |
