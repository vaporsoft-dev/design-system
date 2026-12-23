# FileIconsData

Data and config files in jade (`#067647` on light, `#47cd89` on dark), family kanji 数..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/data/<ext>.svg` and `icons/files/dark/data/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.json` | an object: braces |
| `.jsonl` | one object per line: braces around a line break |
| `.yaml` | keys and indented list items |
| `.toml` | an array of tables, [[ ]] |
| `.xml` | nested tags, < <> > |
| `.csv` | values in rows, split by commas |
| `.tsv` | a tab stop and aligned columns |
| `.parquet` | columns stored in row groups |
| `.db` | a database cylinder |
| `.env` | a variable sign, $ |
| `.ini` | a [section] over its keys |
| `.cfg` | settings sliders |
| `.reg` | a hive of keys: a tree |
| `.proto` | a message between two services |
| `.ipynb` | notebook cells with their run marks |
| `.lock` | pinned versions: a padlock |
