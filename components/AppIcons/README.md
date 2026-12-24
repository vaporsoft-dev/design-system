# AppIcons

Each product has one master: an ink plate, the product kanji in paper, and a square of the product colour at the lower right. Only the plate changes between platforms.

- **Use it for** the icon of a Vaporsoft app.
- **Not for** an app of your own, which needs its own mark.

| Platform | Plate | Corners |
| --- | --- | --- |
| macOS | 52 of 64 (the standard margin) | 22% |
| Windows | 58 of 64 | 4% |
| Linux | 56 of 64 | 10% |

Below 32 px the plate fills the canvas, the first kanji fills the plate and the square grows to 3 px, so products stay apart in a taskbar or tray. On the dark theme the plate gets a 1 px edge so it doesn't sink into the ground. Product colours: NFTY violet, Kata cobalt, Akira carmine, Akira MCP teal, Sen jade, CRISPR amber, Loom slate, Vaporsoft carmine.

## Files

The drawings come from `icons/src/apps.json` (`npm run icons`). Text is drawn as outlines, so no file needs a font.

| File | Use |
| --- | --- |
| `icons/apps/{light,dark}/<product>-{win,mac,lin}.svg`, `-16.svg` | Pages and interfaces |
| `icons/apps/ico/<product>.ico` | Windows app, window and tray icon (16, 20, 24, 32, 48, 64, 256) |
| `icons/apps/ico/<product>-tray-dark.ico`, `-tray-light.ico` | A plain kanji for a dark or a light taskbar (16, 20, 24, 32) |
| `icons/apps/png/<product>-<size>.png`, `<product>-tray-{dark,light}-<size>.png` | The same pictures as PNG, up to 512 |
