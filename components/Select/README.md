# Select

A closed select looks like a text field with a chevron. Make the field a `<button class="iw sel" aria-haspopup="listbox" aria-expanded="false">` and put its list (`.lb`, `hidden`) right after it: the list then floats below with the Float shadow, and `js/vaporsoft.js` opens it, moves through it and shows the pick in the field.

- **Use it for** one or more out of more than about five options.
- **Not for** two to five options that fit side by side; use ButtonGroup.
- Options are 34 px rows; the selected one has the carmine tint and a check.
- Groups get a mono heading. Keyboard: arrows move, Enter picks, Esc closes, typing jumps.
- **Combobox**: a text field that filters the list as you type; the matched part is carmine.
- **Multi**: picked values show as chips inside the field.
