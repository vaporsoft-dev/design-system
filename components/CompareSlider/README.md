# CompareSlider

For CRISPR and NFTY results. Two images share one frame; a carmine line with a square grip splits them. Drag or use the arrow keys; label each side in mono. Start at the middle.

- **Use it for** two pictures of the same thing, before and after.
- **Not for** two different things; put them side by side.

## Behaviour

With `js/vaporsoft.js` the grip is a slider: the arrows move it by 2%, with Shift or Page Up and Page Down by 10%, Home and End show one side whole. Its name comes from the two labels. `change` says that a person moved it.

## Styles

Add one class to `.cmpr`.

| Class | Look | Use |
| --- | --- | --- |
| `.cmpr` | Carmine line with a square grip; labels on panel | The default |
| `.sv-ink` | Ink line, grip and label plates | Images that are mostly red or warm |
| `.sv-hairline` | 1 px line with a small carmine square; framed labels | Detailed images where the line must not cover pixels |
| `.sv-tabs` | Labels as tabs in the top corners, grip on the bottom edge | Before and after with long labels |
