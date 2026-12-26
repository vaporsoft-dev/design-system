# DataInspector

For settings files, API responses and NFTY metadata. Mono rows with a toggle, keys in indigo, strings in green, numbers in gold, booleans in carmine. Hover a row to copy its path. Collapsed objects show their size.

- **Use it for** JSON that people look into.
- **Not for** settings people change; use FormSection.

## Behaviour

With `js/vaporsoft.js`, `vsData.show(el, value)` writes any value into a `.ji`, open two levels deep. `{ open: 1 }` opens fewer.

- A press on the triangle, or Enter, opens and shuts what is in a row.
- The copy key copies the path of the row, as `sensors[0].name`.
- Markup you write yourself works too: `--d` on a row is its depth.
