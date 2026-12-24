# Gallery

Pictures or cards in as many columns as fit, for a folder of pictures or a set to choose from. The chosen one has a carmine frame.

- **Use it for** many pictures of one kind.
- **Not for** values to compare; use Table. A few cards with text; use CardGrid.

`--tile` is the width of a tile and `--tile-h` its height, 128 px if you leave them out. The tiles stand in the middle; with `fill` they get wider instead, so that they fill the width. Tiles out of view cost almost nothing, so a gallery can hold thousands.

## Behaviour

With `js/vaporsoft.js` one tile is chosen at a time, by a click or with the arrow keys, Home and End. Up and Down go to the line above or below. The gallery sends `vs:select` with `item`, and `vs:open` on a double click or Enter.

## In apps

`<vs:Gallery ItemsSource="{Binding Pictures}" SelectedItem="{Binding Selected}" TileWidth="120" TileHeight="144">` with an `ItemTemplate` for the tile. Only the tiles in view and one spare line exist. `Stretch="True"` fills the width, and `Activated` is the event of a double click or Enter.
