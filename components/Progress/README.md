# Progress

A 4 px track with a carmine fill and the value in mono. Use the indeterminate bar when the length is unknown, the loom meter (nine squares filling in reading order, 11% each, the current one at its own share of carmine; set `--v` on `.lmeter`) for a single figure in a small space, and step marks for multi-step flows ("Step 2 of 4"). Always say what is happening in words beside it.

- **Use it for** work that ends, or how much of something is used.
- **Not for** waiting without a measure; use Loader.

## Styles

Every style reads the fill from `--v` (`style="--v:40%"`) and eases to a new value in 220 ms. Add `.ind` to any of them for the indeterminate form.

| Class | Look | When to use |
| --- | --- | --- |
| `.pbar` | a 4 px track with a carmine fill | the default |
| `.pbar.sv-rail` | a hairline track, a 2 px fill and a needle at its head | quiet panels and status bars |
| `.pbar.sv-seg` | twenty cells; the fill snaps to whole cells | things you can count: checks, files, steps |
| `.pbar.sv-tick` | a 2 px rail over a ruler, a tick each tenth and a long one at the half | measuring and calibrating |
| `.pbar.sv-frame` | the fill inside a closed hairline frame | gauges and the main progress on a page |
