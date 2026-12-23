# FileIconsExecutables

Executables files in carmine (`#a11f31` on light, `#e5566b` on dark), family kanji 実..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/bin/<ext>.svg` and `icons/files/dark/bin/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.exe` | an app that runs: a window with a play mark |
| `.msi` | an installer: arrow down into a tray |
| `.msix` | an app package going in: a sealed parcel and an arrow |
| `.dll` | a library: books on a shelf |
| `.sys` | a driver: a chip with its pins |
| `.bin` | binary digits, 10 |
| `.appimg` | one file that runs: a page with a play mark |
| `.deb` | a parcel with its tag |
| `.rpm` | a parcel linked to the package it depends on |
| `.flatpak` | a sandbox: a dashed boundary around the app |
| `.snap` | an app that updates itself: box and turning arrow |
| `.dmg` | a disk image to mount: the eject mark |
| `.pkg` | an installer box, flaps open, its contents going in |
| `.apk` | an app for a phone: arrow into the handset |
| `.iso` | an optical disc |
