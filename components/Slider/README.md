# Slider

A 2 px track with a carmine fill and a 16 px ring thumb. Show the value in mono beside or above. Range sliders have two thumbs and fill between them. Stepped sliders show ticks and snap. Arrow keys move one step; Page Up and Down move ten.

- **Use it for** a value where the feel matters more than the number, such as volume.
- **Not for** an exact number; use NumberStepper.

## Behaviour

With `js/vaporsoft.js` the whole `.sld` can be dragged and pressed. Its limits and value are on the thumb: `aria-valuemin`, `aria-valuemax` and `aria-valuenow`.

- `data-step` on the `.sld` is its step. With ticks (`.tc`), each tick is a step.
- The arrows go one step, Page Up and Page Down ten, Home and End to the ends.
- `input` comes on the way, `change` at the end. `vsValue.get(el)` and `vsValue.set(el, 40)` read and set it, and in a form it is sent under its `data-name`.
- For two thumbs see RangeSlider.
