# Table

For data people compare. Mono capital headers on the well; 1 px rows; numbers right-aligned in mono.

- **Use it for** comparing rows by two or more values.
- **Not for** names and values of one thing; use DetailList.
- **Sorting:** the sorted column's header turns ink with a carmine arrow; set `aria-sort`.
- **Selection:** a checkbox column; selected rows get the tint and a carmine edge.
- **Row actions:** icon buttons at the row's end, visible on hover and focus.
- **Dense** (`.t.dn`): 6 px rows for desktop apps.
- **Share bar:** `class="share" style="--share:.4"` on a row shows a share from 0 to 1 behind it.
- **Another order:** see Reorder.
- Empty and loading states use EmptyState and Skeleton inside the table body.

## In apps

`<vs:Table>` sorts, selects and shows only the rows in view. `RowMenu` is the menu of a row by right click, `RowShare` the bar behind it. A `Column` can be hidden with `IsVisible`, and `FirstSort` says how its first click sorts.
