# Select

A closed select looks like a text field with a chevron. Make the field a `<button class="iw sel" aria-haspopup="listbox" aria-expanded="false">` and put its list (`.lb`, `hidden`) right after it: the list then floats below with the Float shadow, and `js/vaporsoft.js` opens it, moves through it and shows the pick in the field.

- **Use it for** one or more out of more than about five options.
- **Not for** two to five options that fit side by side; use ButtonGroup.
- Options are 34 px rows; the selected one has the carmine tint and a check.
- Groups get a mono heading. Keyboard: arrows move, Enter picks, Esc closes, typing jumps.
- **A long list**, or several at once: use Combobox, which finds as you type.

## Behaviour

- `data-value` on an option is its value, else its text. `change` on the field says that a person picked one, and `vsValue.get(field)` and `vsValue.set(field, value)` read and set it.
- In a form it is sent under the `data-name` of the field.
