# FileIconsMedia

Media files in teal (`#0e7490` on light, `#3cc8d6` on dark), family kanji 映..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/med/<ext>.svg` and `icons/files/dark/med/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.mp4` | a play mark |
| `.mov` | a strip of film |
| `.mp3` | a pair of notes |
| `.flac` | a full waveform |
| `.wav` | a sampled wave: steps of PCM |
| `.mid` | piano keys |
| `.ttf` | a letter pair, Aa |
| `.woff` | a letter that loads: A and an arrow down |
| `.glb` | a cube |
| `.obj` | a triangle mesh |
| `.stl` | a printer nozzle laying down layers |
