# ButtonGroup

Three ways to put related actions together.

- **Use it for** two to five related actions, or one choice out of a few.
- **Not for** main navigation; use Tabs or Sidebar.
- **Joined** (`.bgroup`): buttons share their borders. Use for two or three equal actions on one object.
- **Segmented** (`.seg`): a single choice between views or modes. Each button has `aria-pressed`; exactly one is pressed. Text or icon only.
- **Split** (`.bgroup` with a trailing `.btn.ic`): the main action plus a menu of alternatives, for example Download and its other formats.

## Styles

| Class | Look | When to use |
| --- | --- | --- |
| `.bgroup` | buttons share their borders | the default |
| `.bgroup.sv-gap` | buttons stand 4 px apart, each in its own frame | actions that are related but not one control |
| `.bgroup.sv-bar` | one closed frame, quiet buttons and short dividers | toolbars inside panels |
| `.seg` | the chosen item fills ink | the default segmented control |
| `.seg.sv-under` | the chosen item keeps the ground and gets a 2 px carmine rule | view switches above content |
| `.seg.sv-mark` | the chosen item gets a carmine tint and edge mark | filters and modes in side panels |
