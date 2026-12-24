# Kbd

`.kbd` draws one key: mono, a strong hairline with a 2 px bottom edge. Join keys with a thin plus in `.kc`. Write the platform's own names: Ctrl on Windows and Linux, ⌘ on macOS. Show shortcuts beside menu items, in tooltips and in the shortcut sheet; never as the only way to do something.

- **Use it for** a key or a shortcut in text, in a tooltip or in a menu.
- **Not for** a list of all shortcuts; use ShortcutSheet.

## Styles

Add one class to each `.kbd`.

| Class | Look | Use |
| --- | --- | --- |
| `.kbd` | Mono key on a hairline with a 2 px bottom edge | The default, everywhere |
| `.sv-flat` | Even hairline on the well, no bottom edge | Inside menus and dense tables |
| `.sv-ink` | Paper glyph on an ink plate | Onboarding and empty states, where the shortcut is the point |
| `.sv-cap` | A 28 px keycap with the legend in its top left corner and a 3 px edge | The shortcut sheet and key diagrams |
| `.sv-text` | No frame; mono letters on a hairline underline | Running text and tooltips with little room |
