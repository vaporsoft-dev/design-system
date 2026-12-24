# NotificationCentre

Opens from the bell. Each item has a glyph tile, a title, one line and a mono time; unread items carry a carmine dot and a faint tint. The header has Mark all read; the list groups by day.

- **Use it for** messages that stay until they are read.
- **Not for** one message that passes; use Toast.

## Styles

Add one class to `.ncen`.

| Class | Look | Use |
| --- | --- | --- |
| `.ncen` | Unread rows tinted with a carmine dot | The default |
| `.sv-edge` | Unread rows marked by a carmine edge | Long lists, where tints add up |
| `.sv-dense` | 24 px tiles and tighter rows | Panels in desktop apps |
| `.sv-plate` | The header on an ink plate | A floating centre over the page |
