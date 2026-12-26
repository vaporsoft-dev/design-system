# UnitField

A number, its unit in mute and two small steps at the end. The number is an `<input type="number">`, so a form sends it.

- **Use it for** an exact number people type: a width, a delay, a rate.
- **Not for** a small count; use NumberStepper. A value found by feel; use Slider.

## Behaviour

- `min`, `max` and `step` on the input are its limits. A number past them goes to the nearest one when the focus leaves.
- The arrow keys step it. The two buttons do the same for the pointer and repeat while they are held.
- `input` and `change` come from the input as always.
- Put the unit in the name too, for people who hear it: `aria-label="Width in pixels"`.
