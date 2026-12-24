# AssetCard

Each brand asset (wallpaper, logo, icon set) gets one card.

- **Use it for** a logo or brand file to preview and download.
- **Not for** a build of an app; use DownloadRow.
- **Preview**: the dark and light versions as two framed tiles on a well, 8 px apart, each captioned 暗 Dark or 明 Light, so you can always tell which is which. The asset id (`A-01`) sits top left.
- **Selection** is never just a border. Every card has a check square at the top right of its preview; the selected card fills it carmine, takes the 2 px carmine frame and an ink-wash ground, and the bar above the grid counts what is selected and offers the bulk action.
- **Facts** are one labelled line each, so the card never grows: formats as file type badges (two, then a `+N` count), sizes as two values and a `+N` count (the full list in its tooltip and the format menu), and the licence in one line that truncates.
- **Footer**: Download with its format menu, and Copy link.

Cards sit three across at 1280 px, two at 760, and all footers line up.

## Styles

Add one class to each `.as7`. Selection still fills the check and frames the card.

| Class | Look | Use |
| --- | --- | --- |
| `.as7` | Framed card with the preview on the well | The default |
| `.sv-flat` | No card frame; only the preview is framed, and selection frames the preview | Large grids |
| `.sv-dense` | Tighter preview and body | Four or more across |
| `.sv-plate` | The preview on an ink plate | Assets that are mostly light |
