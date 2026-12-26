# ControlSizes

Every control that sits in a row takes one of four heights, so buttons, fields, selects, toggles and switches line up without nudging.

| Size | Height | Padding | Label | Glyph | Switch | Use |
| --- | --- | --- | --- | --- | --- | --- |
| `xs` | 24 | 8 | 10 | 12 | — | chips, tags, inline actions |
| `sm` | 28 | 12 | 11 | 14 | 28 × 16 | tables, inspectors, toolbars |
| default | 32 | 16 | 12 | 16 | 36 × 20 | everywhere else |
| `lg` | 40 | 20 | 13 | 16 | 44 × 24 | one hero action per screen, touch |

The ratios are fixed: horizontal padding is half the height; an icon button is a square of the height; a switch track is twice its height less 4 px, and the knob is the height less 4 px, centred by flex. Badges and keys are 20 px and are not controls. No control of a row is drawn shorter than 24 or taller than 40.

These are the sizes people see. On a page made for fingers the target is 44 px tall, and the row or the space around the control makes the rest: a switch of 20 px in a row of 44 px. In a desktop app the control itself is the target.

The tokens are `--vs-h-xs`, `--vs-h-sm`, `--vs-h-md` and `--vs-h-lg`.
