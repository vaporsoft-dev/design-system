# ThemeToggle

A three-way segmented control. Put `data-theme-switch` on the group and `value="light"`, `"dark"` or `"system"` on its buttons, and `js/vaporsoft.js` does the rest: it sets `data-theme` on `<html>` (or on the nearest wrapper with its own `data-theme`), remembers the choice for the page, and while **System** is picked it follows the device's light or dark setting as it changes. The button pressed in the markup is the default until someone picks another.

- **Use it for** choosing light, dark or the theme of the system.
- **Not for** other settings; use Choice.

In a tight header, use one icon button with `data-theme-switch` and no value: it cycles light → dark → system and keeps the current state in its `aria-label`.

## Change-over styles

Put the class on the element with `data-theme-switch`. They use the browser's View Transitions; where it has none, and under reduced motion, the change is instant.

| Class | Look | When to use |
| --- | --- | --- |
| none | the theme changes at once | the default |
| `.sv-fade` | the old theme fades into the new one | most sites and apps |
| `.sv-sweep` | the new theme wipes across from the left | product pages and the site |
| `.sv-open` | the new theme opens out from the button that was pressed | a single toggle in a header |
