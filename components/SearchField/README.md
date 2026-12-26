# SearchField

A text field with a leading search glyph and a trailing shortcut hint (`/` or `Ctrl K`). Once there is text, the hint becomes a clear button. Results drop below in a list with the matching part in carmine and a count in the footer.

- **Use it for** finding something in a list, a page or a site.
- **Not for** narrowing a list by fixed values; use FilterBar.

## Behaviour

With `js/vaporsoft.js`, a field with the class `.srch`:

- shows the clear button while it has text, and the hint while it is empty
- clears on Esc or on the button, and sends `input`, so a list that filters follows
- takes the focus when the keys in its hint are pressed anywhere on the page. A hint without Ctrl, Alt or ⌘ does nothing while someone types in another field

To make it the door to a CommandPalette, put `data-opens` with the id of the palette on the `.srch`.

For a hint of two keys, write `<span class="kc"><kbd class="kbd">Ctrl</kbd><kbd class="kbd">K</kbd></span>`.

## In apps

`<vs:SearchField Shortcut="Mod K"/>` does the same. `Mod` is Ctrl, and ⌘ on a Mac.
