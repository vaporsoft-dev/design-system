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

## Behaviour

With `js/vaporsoft.js`:

- **Sort:** give a header `aria-sort="none"`, or `ascending` or `descending` for the one the rows are already in. It becomes a button. Names go by the numbers in them (v2.9 before v2.10), number columns (`class="r"`) start with the largest, and empty cells stay last. `data-sort` on a cell is what it sorts by when its text won't do, such as a date, or sizes in both MB and GB.
- `vs:sort` comes first, with the `column`, its `name` and the `direction`. Call `preventDefault()` to sort on the server.
- **Select:** a `.cbx` in the first cell of a row chooses the row, the one in the header all of them.
- **Widths:** `data-resize` on the table lets people drag the edge of a header, or move it with the arrow keys.

## In apps

`<vs:Table>` sorts, selects and shows only the rows in view. `RowMenu` is the menu of a row by right click, `RowShare` the bar behind it. A `Column` can be hidden with `IsVisible`, and `FirstSort` says how its first click sorts.
