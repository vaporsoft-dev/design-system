# FileIconsArchives

Packages and archives files in amber (`#b54708` on light, `#fdb022` on dark), family kanji 包..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/arc/<ext>.svg` and `icons/files/dark/arc/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.zip` | a zipper: interlocking teeth over the slider |
| `.7z` | a press squeezing a block |
| `.rar` | volumes of one archive |
| `.tgz` | a tape archive: a cassette |
| `.gz` | a spring pressed between two plates |
| `.jar` | a jar with its lid |
| `.nupkg` | a parcel with its tape |
| `.whl` | a wheel |
| `.gem` | a cut gem |
| `.crate` | a wooden crate |
| `.vsix` | an extension: a puzzle piece |
