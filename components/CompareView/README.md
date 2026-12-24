# CompareView

Two sets of values beside each other. A green `+` is new, a red `−` is gone, and a carmine `~` has another value. The switch hides what is the same.

- **Use it for** two states of one thing, such as two snapshots, or settings before and after.
- **Not for** two texts; use DiffView. Two pictures; use CompareSlider.

## Behaviour

`vsCompare.show(el, before, after)` from `js/vaporsoft.js` fills the table from two objects or two lists of `[name, value]`, and finds what changed whatever the order. The rows go by the second set. The class `only` hides what is the same, and the line at the top counts the changes. You can also write the rows yourself, with the classes `chg`, `add` and `del`.

## In apps

`<vs:CompareView Before="{Binding First}" After="{Binding Second}" BeforeTitle="Monday" AfterTitle="Today"/>`. The two can be dictionaries, pairs or tuples, and lists that change are followed. `OnlyChanges` is the switch.
