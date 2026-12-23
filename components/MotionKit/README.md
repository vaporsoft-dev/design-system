# MotionKit

More motion in the same grammar as Motion: short distances, square shapes, one carmine accent, and nothing that bounces more than once.

| Move | Timing | Where it goes |
| --- | --- | --- |
| Count up | 1.2 s steps | stat blocks when a number changes |
| Type out | steps, 60 ms per glyph | the terminal prompt, empty search hints |
| Brush reveal | slow · out, wipe left to right | the 仮想 mark on the cover and splash |
| Loom weave | 1.8 s loop | the nine squares fill in the weave order, then clear; long jobs |
| Step fill | base · std per step | uploads and exports with known stages |
| Shimmer | 1.4 s loop | skeleton rows while a list loads |
| Badge pop | quick · out, one overshoot | a count that just went up |
| Expand | base · out | accordions and disclosure rows |
| Toast stack | slow · out | a second toast pushes the first up by its height |
| Copy to check | instant | copy buttons: the glyph swaps, the label reads Copied for 1.6 s |
| Seal draw | slow · out | the hanko frame draws, then the kanji lands |
| Ticker | linear loop | release notes and status lines in the footer |
| Lift | quick · out | cards and tiles under the pointer rise 2 px with the lift shadow |
| Ping | 1.8 s loop | live devices: a square ring grows and fades |
| Reorder | base · std | a dragged row takes the gap; its neighbour slides by one row |
| Focus walk | quick · out | the focus ring moves to the next control on Tab |

Every move stops under `prefers-reduced-motion`; state changes then happen at once.

## Number change

| Class | Look | When to use |
| --- | --- | --- |
| `.mk-cnt` | an odometer: each digit column rolls to its value | the default for a stat that lands once |
| `.mk-num` | counts from the old value to the new one in 600 ms | totals and counters that change often |
| `.mk-num.sv-roll` | the new value rises in as the old one leaves upwards | small counts: unread, items, seats |
| `.mk-num.sv-flash` | swaps at once and marks the change with a carmine tint and rule | live figures you need to notice |

Change a value with `vsMotion.number(el, 128)`. Use whole numbers; keep units outside the element.
