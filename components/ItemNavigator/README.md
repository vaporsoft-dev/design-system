# ItemNavigator

A compact position in a finite collection. Previous and next step one item at a time. Use it beside facts in a card, in a detail heading, or in a gallery's selected-item view; it does not own the item content.

- **Use it for** choosing which one of several related items to inspect.
- **Not for** scrolling a list or skipping pages of results; use Pagination.

## Looks

| Look | Use |
| --- | --- |
| Inline (default) | The selected number starts at the leading content edge in carmine; the quieter total follows, and outlined keys sit on the other edge. |
| Framed | A joined three-part strip with the current number and total centred between the keys. Use in a detail toolbar or a self-contained instrument. |

On the web add .framed to .item-nav for the second look. In apps set Look="Framed"; constrain width when the navigator belongs to a compact toolbar. Both looks reserve the current numeral width according to the total (e.g. two digits for 12 items). The constant 8px gap and anchored total keep the position stable when 9 becomes 10. Both looks use the regular 32px button height and start at a 144px minimum; give two-digit counts about 160px of room, and longer counts their intrinsic width.

## Behaviour

The index is zero-based and its visible position is one-based. Previous and next stop at the ends. Empty has index -1 and reads 0 of 0; one item reads 1 of 1. Unavailable actions are disabled. Left and Right step, Home and End go to the ends when focus is within the navigator. Buttons also respond to Enter and Space. The position is available to assistive technology. Changing the inventory does not rotate or wrap the selection. Reaching either end through navigation briefly tints the corresponding arrow (100 ms in, 380 ms out). The tint sits behind the glyph, never beside the position text. A blocked action does not replay it; reduced motion omits it. Keyboard focus stays visible until you move focus; a pointer click does not acquire a keyboard outline.

On the web use .item-nav with data-item-count and data-selected-index. Update those attributes when the inventory changes: the index is clamped even if the collection shrinks. A user change emits vs:itemnavigate with detail { index, count }. Listen to it to show the new item. Initial state and programmatic attribute updates do not emit user navigation events.

## In apps

`<vs:ItemNavigator ItemCount="{Binding Count}" SelectedIndex="{Binding SelectedIndex, Mode=TwoWay}"/>`

Avalonia, WPF and WinUI 3 have the same two properties. Use the explicit TwoWay binding for the selected index. Give each navigator a meaningful accessible name when several appear together. The host owns item identities and content. On a changing inventory, keep a selected item by its stable domain key and then reconcile the resulting index against the new count; do not use a list position as an identity.


### User intent in native apps

Use `SelectedIndex` with a two-way binding for ordinary, fixed-context collections. If the same control is rebound to a different collection or model, and selection must be persisted by the host, bind `ItemCount` and `SelectedIndex` one-way and listen to `SelectionInvoked` (Avalonia, WPF, WinUI). Its `ItemNavigationEventArgs.SelectedIndex` is the accepted zero-based index. It fires once after a successful user-initiated move, never for count/index updates, clamping, context rebinds or blocked endpoint input. The host owns its stable item identity; the navigator only owns the displayed position. This is additive to the existing two-way binding API.
