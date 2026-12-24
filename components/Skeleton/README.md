# Skeleton

Shapes in the hairline colour with a slow shimmer, drawn in the size of what will arrive: a title bar, two lines of text, a row of chips. Never show a skeleton for less than 300 ms or for more than a few seconds; past that, say what is taking long.

- **Use it for** content that loads in a known shape.
- **Not for** work a person started; use Progress.

## Styles

| Class | Look | When to use |
| --- | --- | --- |
| `.sk` | a soft light sweeps across | the default |
| `.sk.sv-pulse` | the block breathes, nothing moves | many skeletons at once; under reduced motion it still shows life |
| `.sk.sv-wipe` | a darker layer draws in from the left, then lifts | content that arrives in order, such as rows |
| `.sk.sv-hatch` | clean-room hatching drifts slowly | media and previews: images, charts, files |

Under reduced motion the sweep, wipe and hatch stop; the pulse may stay.
