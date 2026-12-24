# LanguageBar

A product's languages from GitHub: one bar split by share, then a legend with the percentage and size. Segments step through the carmine ramp by lightness (`carmine-fill`, `carmine-200`, `carmine-50`, `carmine-700`), and the legend always names each one.

- **Use it for** the languages of a repository.
- **Not for** other shares; use the share bar in Chart.

## Styles

Add one class to `.lbar`; give the legend `.lleg` the same class for the ink ramp.

| Class | Look | Use |
| --- | --- | --- |
| `.lbar` | 14 px bar in the carmine ramp | Product pages, the default |
| `.sv-thin` | 4 px bar | Cards and repo rows |
| `.sv-framed` | Segments inside a closed hairline frame on the well | Spec sheets |
| `.sv-mono` | Ink ramp from ink to hairline | Beside carmine charts, or where carmine means something else |
