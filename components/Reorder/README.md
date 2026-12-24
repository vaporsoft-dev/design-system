# Reorder

Lets people put the rows of a list, a tree or a table in another order. A carmine line shows where the row lands.

- **Use it for** rows whose order means something, such as layers.
- **Not for** a sorted table; its rows have their order already.

Add `data-reorder` to what holds the rows: a `.lst`, a `.tree` or a `<tbody>`. With a `data-grip` in the rows they are dragged by it alone, which is also how it works by finger. A row with `data-fixed` stays.

## Behaviour

`js/vaporsoft.js` moves the row by mouse, by finger on the grip, and with Alt+Up and Alt+Down. Esc, or letting go outside the list, cancels. In a tree a row takes what is in it along and stays in its parent.

The list sends `vs:move` with `item`, `parent`, `from` and `to`. The row then moves by itself. An app that draws its list from data calls `preventDefault()` and moves the item there.

## In apps

`vs:Reorder.IsEnabled="True"` on a ListBox, a TreeView or a Table, and `vs:Reorder.Moved="…"` for the event. The list isn't changed: move the item with `list.Move(e.From, e.To)`. `vs:Reorder.IsGrip` makes a part of the row its grip.
