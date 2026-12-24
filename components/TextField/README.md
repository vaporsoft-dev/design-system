# TextField

The base input. A mono capital label sits above a 44 px well with a strong hairline.

- **Use it for** one line of text, with its label and hint.
- **Not for** several lines; use TextArea. Search; use SearchField.
- **Parts:** label (with optional "Optional"), the well, optional prefix or suffix block, optional leading glyph, hint, message, count.
- **States:** default, hover (soft border), focus (ink border plus a 3 px carmine-tint ring), filled, error (vermilion border and message), success (green border and message), disabled (50%).
- Errors say what went wrong and how to fix it: "Email is missing an @."
- Tie the hint and message to the input with `aria-describedby`; set `aria-invalid` on error.
