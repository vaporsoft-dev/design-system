# Popover

Attached to the control that opened it, with a 10 px pointer. Holds a short explanation, a small form or a few choices. Opens on click, closes on Esc or a click outside, and returns focus to its control.

- **Use it for** a few controls that belong to one button.
- **Not for** a list of actions; use Menu.

## Behaviour

With `js/vaporsoft.js`, a button with `aria-haspopup="dialog"` opens the `.pop` that its `aria-controls` names, or the one right after it. Write it `hidden`. It stands where there is room, and its pointer stays on the button.

- The focus goes to the first field, and back to the button when it closes.
- Esc, a press elsewhere, the button itself and anything with `data-close` close it.
- From code: `vsPop.open(popover, button)` and `vsPop.close(popover)`.

## Styles

Add one class to `.pop`.

| Class | Look | Use |
| --- | --- | --- |
| `.pop` | Lifted panel with a pointer | The default |
| `.sv-flat` | No shadow, ink frame and pointer | Dense tools |
| `.sv-edge` | Carmine top rule and pointer | Explanations tied to a brand control |
| `.sv-band` | The title on a band | Small forms |
| `.sv-ink` | Ink plate | Over light media and in tours |

## Motion

Motion styles combine with any look. Under reduced motion they keep only the fade.

| Class | Look | Use |
| --- | --- | --- |
| default | Appears at once | Keyboard use |
| `.sv-mo-fade` | Fades in | Any look |
| `.sv-mo-drop` | Fades in from 6 px above | Panels below their control |
| `.sv-mo-unfold` | Revealed from the top down, pointer first | Larger panels |
