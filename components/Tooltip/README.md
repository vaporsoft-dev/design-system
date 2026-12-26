# Tooltip

Ink on paper (paper on ink in dark), 12.5 px, 4 px corners, a small pointer. Shows after 500 ms on hover and at once on focus; never holds anything you must read or press. Add the shortcut as a key.

- **Use it for** naming an icon button, or the full text of a cut one.
- **Not for** anything people must read; use Callout.

## Behaviour

With `js/vaporsoft.js`, `data-tip` on a control is enough, and `data-tip-keys` adds its shortcut:

```html
<button class="btn ic" type="button" aria-label="Copy" data-tip="Copy" data-tip-keys="Ctrl C">…</button>
```

For a tip with a style, write a `.tip` with an `id` and `hidden`, and name it in the `aria-describedby` of the control.

- It shows after 500 ms of the pointer and at once for the keyboard. Next to one that shows, the next comes at once.
- It goes with the pointer, with Esc and with a press. Touch shows none.
- It is above the control, or below where there is no room.

## Styles

Add one class to `.tip`.

| Class | Look | Use |
| --- | --- | --- |
| `.tip` | Paper text on ink with a pointer | The default |
| `.sv-paper` | Ink on panel inside a hairline, framed pointer | Over dark surfaces and media |
| `.sv-carmine` | Paper text on carmine | One hint in a first-run tour |
| `.sv-label` | Mono capitals, no pointer | Icon buttons on toolbars |

## Motion

Motion styles combine with any look. Under reduced motion they keep only the fade.

| Class | Look | Use |
| --- | --- | --- |
| default | Appears at once | Keyboard focus |
| `.sv-mo-fade` | Fades in over 140 ms | Any look |
| `.sv-mo-rise` | Fades in from 8 px below | Tips above their control |
| `.sv-mo-wipe` | Revealed from the start edge | Long labels |
