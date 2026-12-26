# Menu

A 230 px list on the panel with the Float shadow. 32 px items with an optional glyph, a label and a shortcut or chevron on the right. Group with hairlines and mono headings; checked items show a carmine tick; the destructive item is last, in vermilion. The right-click menu is the same component at the pointer.

- **Use it for** a list of actions for a button or a thing.
- **Not for** choosing a value in a form; use Select.

## Behaviour

With `js/vaporsoft.js`, a button with `aria-haspopup="menu"` opens the `.mnu` that its `aria-controls` names, or the one right after it. Write it `hidden`. It opens below its button, or above where there is no room, and nothing cuts it off.

- The arrows, Home, End and a letter move, Enter and Space press the line, Esc closes. The focus goes back to the button.
- A line is a `<button class="mi" role="menuitem">` or a link. Its `click` comes after the menu has closed.
- `menuitemcheckbox` and `menuitemradio` turn their check and send `change`. Its place is a `<span class="ckx"></span>` at the start of the line.
- **A menu in the menu:** a line with `aria-haspopup="menu"` and its own `.mnu` right after it, with a chevron in a `<span class="cv">` at its end. It opens after a moment of the pointer, or with Right.
- **By the other mouse button:** `data-menu="id"` on an area opens that menu at the pointer, or with the menu key. `vs:menu` comes first, with the `target` it was opened on; `preventDefault()` leaves the menu of the browser. Phones from Apple have no such press, so never put the only way to an action in it.
- From code: `vsPop.open(menu, button)` and `vsPop.close(menu)`.
