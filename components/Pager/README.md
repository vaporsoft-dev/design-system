# Pager

Shows where you are in snap sections or a gallery. The current mark stretches to 22 px in carmine; numbers in mono beneath. Each mark is a button with its section's name.

- **Use it for** moving between full-screen sections.
- **Not for** pages of a list; use Pagination.

## Styles

Add one class to `.pgr2-v` or `.pgr2-h`.

| Class | Look | Use |
| --- | --- | --- |
| default | Marks that stretch to a carmine bar for the current one | Snap sections and galleries |
| `.sv-square` | Square marks; the current one fills carmine and keeps its size | Small galleries and carousels |
| `.sv-num` | Numbers in cells, the current one on carmine; the horizontal pager keeps only its count | Long sequences, where the count matters |
| `.sv-rail` | One rail with the current section marked on it | Docs-like long pages |

## In apps

The `PipsPager` of Avalonia and WinUI 3 has this look: `<PipsPager NumberOfPages="5" SelectedPageIndex="{Binding Page}"/>`. WPF has none.
