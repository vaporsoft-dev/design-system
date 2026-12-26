# HoverCard

Appears after 500 ms over a name or a repo link and stays while the pointer is on it. Lift shadow, 280 px wide: identity, one line, two or three badges. Never put the only way to an action inside it.

- **Use it for** a preview of a person or repository under a link.
- **Not for** things people must click; use Popover.

## Behaviour

With `js/vaporsoft.js`, `data-card="id"` on a link shows that `.hcard` below it. Write the card `hidden`.

- It shows after 500 ms of the pointer and at once for the keyboard, and stays while the pointer is on the card.
- Esc, a press and leaving both close it. Touch opens the link and shows no card, so the page behind the link has to say the same.

## Styles

Add one class to `.hcard`.

| Class | Look | Use |
| --- | --- | --- |
| `.hcard` | Lifted with a shadow | The default |
| `.sv-flat` | No shadow, ink frame | Dense tools, or over busy grounds |
| `.sv-edge` | Carmine top rule | Repositories and products |
| `.sv-band` | Identity on a band | People |

## Motion

Motion styles combine with any look. Under reduced motion they keep only the fade.

| Class | Look | Use |
| --- | --- | --- |
| default | Appears at once | Keyboard focus |
| `.sv-mo-fade` | Fades in | Any look |
| `.sv-mo-drop` | Fades in from 6 px above | Cards below their link |
| `.sv-mo-unfold` | Revealed from the top down | Larger cards |
