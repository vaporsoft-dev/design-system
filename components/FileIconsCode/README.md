# FileIconsCode

Code files in cobalt (`#175cd3` on light, `#6cb6ff` on dark), family kanji 符..

Use `fi(ext, size)` for the icon, `ft(ext, family)` in cards and lists, and `ftx(ext, family)` for the inline 16 px badge. Exported as `icons/files/light/code/<ext>.svg` and `icons/files/dark/code/<ext>.svg`, each with a `-16` and `-32` master.

## Glyphs

Every type has its own glyph, drawn to the glyph rules and kept in `icons/src/file-glyphs.json` (build: `node scripts/icons/build-file-icons.mjs`).

| Type | Glyph |
| --- | --- |
| `.cs` | a sharp sign: upright stems, rising bars |
| `.ts` | a generic type parameter, <T> |
| `.js` | the fat arrow of an arrow function, => |
| `.jsx` | a component tag, </> |
| `.py` | the interactive prompt, >>> |
| `.rs` | the fn keyword, drawn in square strokes |
| `.go` | the short declaration, := |
| `.c` | a pointer into a row of memory cells |
| `.cpp` | two plus signs, ++ |
| `.h` | the start of an include, #< |
| `.java` | a coffee bean |
| `.kt` | the elvis operator, ?: |
| `.swift` | the return arrow of a signature, -> |
| `.rb` | block parameters between pipes, |x| |
| `.php` | the opening tag, <? |
| `.lua` | the not-equal operator, ~= |
| `.dart` | the cascade, .. |
| `.zig` | an anonymous struct literal, .{} |
| `.scala` | placeholders in a function, _ + _ |
| `.r` | the assignment arrow, <- |
| `.ex` | the pipe operator, |> |
| `.hs` | a lambda, λ |
| `.fs` | array brackets, [| |] |
| `.vb` | the not-equal operator, <> |
| `.asm` | instructions with a jump back to the top |
| `.html` | a page on the web: the globe |
| `.css` | the box model: margin, border, content |
| `.vue` | template interpolation, {{ }} |
| `.svelte` | a logic block, {#} |
| `.sh` | the shebang, #! |
| `.ps1` | a prompt and cursor, >_ |
| `.bat` | the @ of @echo off |
| `.make` | a build gear |
| `.docker` | a shipping container |
| `.nix` | the attribute-set update, // |
| `.tf` | a plan: add, change, destroy |
| `.sql` | a relational join, ⋈ |
| `.graphql` | a query tree: one root, two fields |
| `.wasm` | a stack machine: values on the stack |
