# FileIconsImages

Images and design files in violet (`#6941c6` on light, `#a48afb` on dark), family kanji 画..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/img/<ext>.svg` and `icons/files/dark/img/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.png` | transparency: a checkerboard |
| `.jpg` | a photograph: hills and sun |
| `.webp` | a picture in a browser window |
| `.gif` | a frame that loops |
| `.svg` | a vector path with its anchors and handle |
| `.ico` | one icon at three sizes |
| `.tiff` | a print-ready picture inside crop marks |
| `.raw` | straight from the camera |
| `.heic` | a photo with its burst behind it |
| `.exr` | high dynamic range: a sun |
| `.psd` | stacked layers |
| `.fig` | a selection with its four handles |
| `.ai` | a pen nib |
| `.blend` | a 3D gizmo: three axes from one origin |
