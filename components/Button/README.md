# Button

Square buttons (2 px corners) with uppercase Space Grotesk labels and a 1 px hairline.

| Role | Class | Use |
| --- | --- | --- |
| Primary | `.btn.p` | carmine fill: the one thing to do on this view |
| Secondary | `.btn` | panel fill, strong hairline, ink on hover |
| Ghost | `.btn.g` | text only: tertiary actions inside panels |
| Ink | `.btn.ink` | ink fill: the main action on a carmine or photo ground |
| Outline | `.btn.ol` | carmine hairline: a second brand action beside a primary |
| Danger | `.btn.d` | signal red, never carmine: things that cannot be undone |

**Sizes** share the control scale, so a button, a field and a select in one row line up: `xs` 24, `sm` 28, default 32, `lg` 40. Padding is half the height (8, 12, 16, 20), labels are 10, 11, 12 and 13 px, glyphs 12, 14, 16 and 16. `.ic` makes a square. Nothing is taller than 40; for touch, keep 40 and give the hit area 4 px of padding outside the frame.

**Busy** (`aria-busy="true"`): the button keeps its width and label and adds one of four motions from the Motion sets card: loom (default), scan, ticks or fill.
