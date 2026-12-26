# Header

The site header: 64px, fixed in pages (shown static here), translucent `bg` with a blur and one hairline. The current section's link is `aria-current="true"` and gets a carmine underline. Under 900px the links fold into a menu button.

- **Use it for** the top of every page of a site.
- **Not for** the title bar of an app; use WindowChrome.

## Behaviour

With `js/vaporsoft.js` the menu button (`.menu`) opens the links as a list under the header. Esc, a link, a press elsewhere and a wider window close it. `aria-expanded` on the button follows by itself.
