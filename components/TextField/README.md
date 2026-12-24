# TextField

The base input. A mono capital label sits above a 32 px well with a strong hairline.

- **Use it for** one line of text, with its label and hint.
- **Not for** several lines; use TextArea. Search; use SearchField.
- **Parts:** label (with optional "Optional"), the well, optional prefix or suffix block, optional leading glyph, hint, message, count.
- **States:** default, hover (soft border), focus (ink border plus a 3 px carmine-tint ring), filled, error (vermilion border and message), success (green border and message), disabled (50%).
- Errors say what went wrong and how to fix it: "Email is missing an @."
- Tie the hint and message to the input with `aria-describedby`; set `aria-invalid` on error.

| Class | What it is |
| --- | --- |
| `fld` | The field: a `label` around the parts below. |
| `f-l` | The label, above the well. |
| `iw` | The well around the `input`, with an icon, prefix or key hint in it. Add `sm` or `lg` for 28 and 40 px. |
| `f-h` | The hint, or the message of an error, below the well. |
| `e` | On `fld`: an error. Set `aria-invalid="true"` on the input too. |
| `ok` | On `fld`: checked and right. |
| `dis` | On `fld`: disabled. Set `disabled` on the input too. |
