# FileIconsSecurity

Security files in ink (`#07080b` on light, `#f2ede6` on dark), family kanji 鍵..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/sec/<ext>.svg` and `icons/files/dark/sec/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.key` | a key |
| `.pem` | armoured text between its dashed lines |
| `.crt` | a certificate with its seal |
| `.sig` | a signature on its line |
| `.gpg` | a shield with a lock |
| `.pfx` | a bundle of key and certificate: a locked case |
| `.kdbx` | a vault |
