# ControlStates

The state matrix every control is checked against. Each state has one rule and every control obeys it the same way.

| State | Rule |
| --- | --- |
| Hover | hairlines turn ink, fills darken 8%, ghost and tab get a 6% ink wash |
| Focus | 2 px `--focus` outline, 2 px offset, around the control box only |
| Pressed | buttons move 1 px down and darken 16%; marks and switches do not scale |
| Busy | `aria-busy="true"`; the control keeps its size and label: buttons and tabs run the loom (12 px, 8 px from the label), fields and links run the scan line, marks and chips tick |
| Error | fields and marks take `--danger` with a 1 px inner line; a failed button offers Retry with the error glyph; links take a dashed danger underline, never a wavy one |
| Disabled | 40% opacity, `pointer-events:none`; say why nearby |

Every control in the matrix is 28 px tall (chips 24), so the rows line up. The busy motions come from the Motion sets card.
