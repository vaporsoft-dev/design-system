# FileIconsDocuments

Documents files in slate (`#475467` on light, `#a4adbd` on dark), family kanji 文..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/doc/<ext>.svg` and `icons/files/dark/doc/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.md` | a heading: # and its text |
| `.txt` | plain lines of text |
| `.pdf` | a fixed layout: a picture box over text |
| `.docx` | text being written: lines and a caret |
| `.xlsx` | a sheet of cells, one selected |
| `.pptx` | a slide on its stand |
| `.rtf` | a paragraph mark, ¶ |
| `.odt` | a set page: a drop cap and justified lines |
| `.tex` | a summation, Σ: typeset maths |
| `.epub` | a book with a bookmark |
| `.srt` | a picture with subtitle lines |
| `.ics` | a calendar page |
| `.vcf` | a contact card |
| `.eml` | an envelope |
| `.log` | entries, each with its mark |
| `.license` | the scales of a legal text |
