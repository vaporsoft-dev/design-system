# Drawer

Slides in from the right edge, 300 to 420 px, over a light scrim. For details and settings that keep the page in view. Close with the X, Esc or a click on the scrim.

- **Use it for** details or a form beside the page it belongs to.
- **Not for** a yes or no; use Dialog.

## Behaviour

A drawer is a `<dialog class="drw">` with the scrim (`.bk`) and the panel (`.pn`) in it. With `js/vaporsoft.js`, a button with `aria-haspopup="dialog"` opens the one that its `aria-controls` names, or the one right after it.

- Esc, a click on the scrim and anything with `data-close` close it. A button with a `value` closes it with that answer.
- From code it is a Dialog: `vsDialog.open(drawer).then((answer) => …)`.
- The focus stays inside and goes back to where it was. A form starts in its first field.
- On a phone it takes the width of the page, but for an edge of the scrim.
