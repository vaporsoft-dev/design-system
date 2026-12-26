# DiffView

Added lines sit on `--diff-add` with a green `+`; removed lines on `--diff-del` with a vermilion `−`. Line numbers stay in the gutter. Long unchanged runs fold into a mute row you can open.

- **Use it for** what changed between two versions of a text.
- **Not for** two pictures; use CompareSlider.

## Behaviour

With `js/vaporsoft.js`:

- `data-fold="3"` on the `.diff` folds unchanged lines, but for three beside each change. A press on a fold opens it.
- A button in its bar with `data-diff="next"` or `data-diff="prev"` goes from change to change. An element with `data-diff="at"` says which one it is, as **2 of 5**.
