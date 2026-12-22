# ThemeToggle

A three-way segmented control. Put `data-theme-switch` on the group and `value="light"`, `"dark"` or `"system"` on its buttons, and `js/vaporsoft.js` does the rest: it sets `data-theme` on `<html>` (or on the nearest wrapper with its own `data-theme`), remembers the choice for the page, and while **System** is picked it follows the device's light or dark setting as it changes. The button pressed in the markup is the default until someone picks another.

In a tight header, use one icon button with `data-theme-switch` and no value: it cycles light → dark → system and keeps the current state in its `aria-label`.
