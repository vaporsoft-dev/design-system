# HoldButton

A carmine fill crosses the button while it is held. Full, the action runs; let go before that and nothing happens.

- **Use it for** something that can't be undone and is done now and then, such as deleting a file for good.
- **Not for** things people do in a row; use ConfirmButton. A decision that needs an explanation; use Dialog.

## Behaviour

- `data-hold` is the time in milliseconds. 1200 is right for most, 800 for small things.
- The pointer, Space and Enter hold it. Letting go, leaving it or losing the focus stops it.
- When it was held long enough it sends `vs:hold`. `click` means nothing here.
- Who can't hold a button, such as someone with a screen reader, presses it: it then says **Press again to confirm** for 5 seconds.
- The fill moves with reduced motion too, because it says how long to hold.
