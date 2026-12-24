# RangeSlider

A slider with two ends on one track, and the fill between them. An end stops at the other one. Show both values in mono beside or above.

- **Use it for** a range where the feel matters more than the numbers, such as from dark to light.
- **Not for** one value; use Slider. Exact numbers; use two NumberSteppers.

Add `track` and set `--ramp` to a gradient to show what the values mean. What is outside the range gets paler. A plain Slider takes `track` too.

## Behaviour

With `js/vaporsoft.js` a press takes the nearer end, and when both are at one place the way you drag decides. The arrow keys, Page Up, Page Down, Home and End move the end with the focus. Set `aria-valuemin`, `aria-valuemax` and `aria-valuenow` on both ends, and `data-step` on the element for steps. It sends `vs:range` with `start` and `end`, and `vsRange.set(el, 20, 60)` sets both. The setter orders the pair and clamps both values to the limits; it preserves off-step values and ignores a pair unless both are finite numbers. A change event reports the resulting pair only when it actually changes. The track edges and Home/End can reach the limits even if the last step is shorter.

## In apps

`<vs:RangeSlider Start="{Binding Darkest}" End="{Binding Lightest}"/>`, with `Step` and a brush in `Track`. On a plain Slider the brush is `vs:SliderTrack.Brush`.
