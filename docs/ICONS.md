# Vaporsoft icon rules

How every Vaporsoft glyph and icon is drawn. Written after reading the icon guides of Apple (Human Interface Guidelines, document icons), Microsoft (Fluent 2, Windows 11 iconography), GNOME (Adwaita symbolic icons), IBM (Carbon UI icons), Lucide and Tabler. Where those guides agree, we follow them. Where they differ, the clean room decides.

## What the guides agree on

1. **One canvas, one stroke, one corner rule.** Every set picks a single grid and stroke width and never mixes them inside an icon or across the set (Lucide, Tabler, IBM, GNOME).
2. **Padding is part of the grid.** Nothing touches the canvas edge: 1 to 2 px of the 24 grid is kept clear (Lucide 1 px, IBM 2 px of 32).
3. **Gaps are at least the stroke width.** Two elements never sit closer than 2 px edge to edge (Lucide, Tabler); a 2 px circle must fit in every inner gap.
4. **Equal weight, not equal size.** A circle, a square and a busy glyph look equally dark when blurred; asymmetric glyphs are centred optically, not by their box (Apple, Lucide).
5. **Front view only.** No perspective, no 3D, no shading in interface glyphs (IBM, GNOME, Apple).
6. **One idea per icon.** Don't repeat shared context, drop detail before you add it, and test at the smallest size (GNOME, Apple).
7. **Snap to the grid.** Points, arc centres and arrow tips sit on whole pixels; diagonals run at 45° or multiples of 15° (IBM, Lucide).
8. **Monochrome first.** Glyphs are one colour (`currentColor`); colour is added by the interface, never baked in (GNOME, Fluent, Apple).
9. **Document icons are paper.** A sheet with a folded corner, a simple centre image at about half the canvas, an optional short label, less detail at small sizes (Apple, Windows).
10. **Modifiers go bottom right.** A badge that adds a state sits in the lower right quadrant (Fluent, Windows).

## The Vaporsoft glyph grid

| Rule | Value |
| --- | --- |
| Canvas | 24 × 24, exported at 16, 20, 24, 32 |
| Padding | 2 px all round: the live area is 20 × 20 (2 to 22) |
| Stroke | 1.5 at 24 and 20, 2 at 16 (so it renders about 1.3 px and matches 13 to 14 px text) |
| Caps and joins | square caps, mitred joins: the clean-room line |
| Corners | square. Arcs only where the object is round (a clock, a coin, a lens) |
| Keylines | circle r 9 (3 to 21), square 16 (4 to 20), portrait 14 × 18 (5 to 19, 3 to 21), landscape 18 × 14 |
| Gaps | at least 2 px edge to edge, so at least 3.5 px centre to centre |
| Angles | 0, 45, 90, and multiples of 15° when the object needs it |
| Dots | a filled 2 × 2 square, never a round dot: the loom square in miniature |
| Nodes | git nodes, share points and route stops are 4 × 4 squares |
| Fill | none, except a dot or one solid detail (record, battery level, selected pane). At 16 px a bar narrower than 4 px is solid (`bar-chart`, `align-top`) |
| Colour | `currentColor` only. Ink on paper, paper on ink. Carmine only for the one thing that matters |

### Checks before a glyph ships

- Blur it beside the circle and square keylines: same darkness.
- At 16 px, every gap still opens and nothing fills in. If a busy glyph fails, give it a simpler 16 px drawing.
- No coordinate outside 2 to 22 except where a stroke cap must reach.
- Same object, same drawing: the page, folder, user, node and arrowhead are shared parts, never redrawn.
- Name it for what it shows (`trend-up`, not `revenue`).

### The 16 px master

At 16 px one pixel is 1.5 units, so a line drawn on a whole unit often lands between two pixels and turns grey. `scripts/icons/pixel-fit.mjs` makes the 16 px master from the 24 px drawing: it moves every straight line, round end and dot to the nearest place where it fills a pixel, by half a pixel at most, and keeps spacing even and frames centred. Draw the 24 px glyph on the grid and let the build do this. Give a glyph its own 16 px drawing only when it has too much detail for 16 pixels; put its line centres on 2.25, 3.75, 5.25 and so on, in steps of 1.5.

## File icons

| Rule | Value |
| --- | --- |
| Grid | 64, with a 32 master and a 16 master |
| Sheet | 40 × 56 (x 12 to 52, y 4 to 60), square corners, 1 px hairline, paper fill |
| Fold | 12 px, solid family colour, no crease shadow |
| Centre image | its own glyph for every type, drawn to the glyph rules, 22 px, in the family colour, centred on the sheet. No two types share a glyph; the family is told by colour |
| Label | extension in mono caps, family colour, 4 characters or fewer, under the glyph |
| 32 master | sheet, fold, the same glyph at 14 px (stroke 2), no label |
| 16 master | sheet, fold, a 6 × 4 colour bar; no glyph |
| Colour | nine families, each tuned twice: a deep tone for light and a bright tone for dark |

Removed from the last version because they made the icon busy: the back sheet, the overlapping colour plane, the content preview, the kanji and loom square on the page, the crease shadow.

## Folders, places and apps

- **Folder**: a back plate with a tab and a front panel, both flat; the front is the family tone, the back 20% darker. An emblem glyph sits centred on the front in paper. No sheet inside, no crop marks, no shadows. Open and empty states change the front panel only.
- **Place**: a folder in ink with its emblem, or for a drive a flat device front.
- **App**: one master per product: ink plate, product kanji in paper, the carmine 3 px square at the lower right. macOS uses the 80% plate with 22% corners, Windows a full square with 4% corners, Linux a 90% plate with 10% corners. Nothing else changes between platforms. Below 32 px the plate fills the canvas and the kanji fills the plate. Text in an icon file is always an outline, so the file needs no font.

**Small sizes.** Folders and places have a 32 and a 16 master, like the file icons:

- At 32 px the emblem is the 16 px master of its glyph, 16 px large, on whole pixels.
- At 16 px the emblem is a mark of whole pixels: 7 rows at most, an even width, one idea. It is drawn as rows of `#` and `.`.
- Drives and devices have a drawing of their own per size: lines are one pixel, on whole pixels, and detail that would blur is left out. The carmine square is 2 px at 32 and 1 px at 16.

## Light and dark

Every icon ships twice. Glyphs: ink `#07080b` on light, paper `#f2ede6` on dark. File, folder and app icons: the sheet takes the theme's panel colour, the hairline its strong line, and each family colour has a dark-theme tone with the same contrast against the dark sheet.

## Choosing a file glyph

Every file type has its own glyph. The family is told by colour; the glyph tells the type.

- **Languages** show their most characteristic piece of syntax, drawn in strokes on the grid, never a logo, mascot or wordmark: `>>>` for Python, `:=` for Go, `fn` for Rust, `λ` for Haskell, `|>` for Elixir, `<?` for PHP, `#!` for shell scripts.
- **Formats** show the idea of the format: rows split by commas for CSV, a tab stop for TSV, notebook cells for IPYNB, a checkerboard (transparency) for PNG, a join for SQL, a cassette (tape archive) for TGZ.
- **Packages** show the thing in their name where that is honest: a wheel for WHL, a cut gem for GEM, a crate, a jar, a puzzle piece for an extension.
- Every glyph is visibly different from every other at 14 px, the size it has on the 32 master.

## Marks of other companies

We don't redraw their logos. A platform gets a plain object that people link to it: `windows` is a window with four panes, `macos` a compact computer, `linux` a shell prompt. Say the name in text beside it.

## Window chrome

Glyphs for custom title bars and app chrome, all in the same drawing: `minimise`, `maximise`, `restore`, `window-close` (caption size, matches the other three), `pushpin` and `pushpin-off` (keep on top), `fullscreen` and `exit-full`, `expand` and `collapse`, `window-new`, `tab-new`, `snap-layouts`, `panel-left-close` / `-open`, `panel-right-close` / `-open`, `panel-bottom-close` / `-open`, `menu`, `more`, `more-vertical`, `drag`, `drag-horizontal`, `apps` (app menu), `arrow-left`, `arrow-right` (back, forward).

**Off states.** An `-off` glyph keeps the full slash from 3,3 to 21,21 and cuts the object away around it, so a clear gap opens on both sides of the slash and nothing crosses it, even at 16 px (`video-off`, `camera-off`, `pushpin-off`). The gap is 4 units from the slash, measured along a grid line. Where the object would sit across the slash, as the pin does, it is drawn at 45° so the slash cuts it once, through the needle; `pushpin` uses the same 45° drawing.

## Sources and builds

The drawings live in source files and the SVGs are built from them, so every change is reproducible:

| Source | Build | Writes |
| --- | --- | --- |
| `icons/src/glyphs/<group>.json`: name to inner markup on the 24 grid, in display order | `node scripts/icons/build-glyphs.mjs` | `icons/glyphs/{current,light,dark}/<group>/<name>{,-16}.svg`, the Glyphs* showcases, `icons/index.html`, and every glyph drawn inline in a component |
| `icons/src/apps.json`: product, kanji and colour | `node scripts/icons/build-app-icons.mjs` | `icons/apps/**` as SVG, PNG and ICO, and the AppIcons showcase |
| `icons/src/file-glyphs.json`: family, type, idea and glyph | `node scripts/icons/build-file-icons.mjs` | the centre glyph of `icons/files/{light,dark}/<family>/<type>{,-32}.svg`, the FileIcons* showcases, snippets and notes |
| `icons/src/folders.json`: folder or place, emblem, 16 px mark, small drawings | `node scripts/icons/build-folder-icons.mjs` | `icons/{folders,places}/{light,dark}/<name>{-32,-16}.svg` and the strips in FolderIcons and PlaceIcons |

All take `--check` to fail when a built file is out of date; `npm run check` runs the checks. `npm run icons` runs the builds, and `npm run generate` runs them first, then writes `icons/manifest.json` and the XAML resources from the files. The file-icon build also refreshes every file icon drawn inline in other components (DownloadRow, ReleaseCard, FileDrop and so on).
