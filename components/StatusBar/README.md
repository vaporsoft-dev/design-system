# StatusBar

28 px at the foot of an app window, mono 11 px. Left: state and selection. Right: progress, sync and version. Never more than five items; anything clickable gets a hover border.

- **Use it for** state that is always true, at the bottom of an app.
- **Not for** a message that passes; use Toast.

## Styles

| Class | Look | Use |
| --- | --- | --- |
| `.sbar` | Across the foot of a window | The default |
| `.sv-float` | A small one, 40 px, that lies on the page | A window without a foot; place it in a corner |
