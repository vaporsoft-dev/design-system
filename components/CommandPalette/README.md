# CommandPalette

Opens with Ctrl K (⌘ K), centred in the top third, 560 px wide with the lift shadow.

- **Use it for** reaching every page and action from the keyboard.
- **Not for** searching one list; use SearchField.
- **Search line** (48 px): the query, a scope chip (`in NFTY`, Tab changes it) and Esc.
- **Groups** under mono headings with their counts.
- **Rows** (40 px): a glyph, the title with the matched letters in carmine, a mono hint under it, and the shortcut on the right.
- **The selected row** uses the system's one selection language: an ink wash, a 2 px carmine edge on the left, the glyph and title in ink, and the shortcut replaced by **Run ↵**, so there is never doubt about what Enter will do. Only one row is ever selected; hover moves it.
- **Footer**: the keys, and the result count on the right.

## Behaviour

With `js/vaporsoft.js` it is a `<dialog class="cp7">` that is not open. `data-keys="Ctrl K"` opens it from anywhere, with ⌘ K on a Mac. So do a button with `aria-controls` and a SearchField with `data-opens="id"`.

Its commands are the rows you write in it, each pressed like a button, or a list:

```js
vsPalette.set(palette, [
  { group: 'Pages', title: 'Releases', hint: '/releases', icon: glyph, run: () => go('/releases') },
  { group: 'Actions', title: 'Export', keys: 'Ctrl E', words: 'save png', scope: 'NFTY', run: exportAll },
]);
```

- It finds every word in any order, in the title, the hint and `words`.
- The arrows, Home and End move, Enter runs, Esc empties the field and then closes. The palette is closed before the command runs.
- A `.cp7-scope` button with `data-scope="NFTY"` keeps to those commands. Tab turns it on and off.
