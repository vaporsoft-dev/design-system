# TableOfContents

A right-hand column on docs pages: a mono heading with its kanji, H2s and indented H3s, the current one marked by a carmine edge as you scroll.

- **Use it for** a long page with headings.
- **Not for** the pages of a site; use Sidebar.

## Behaviour

With `js/vaporsoft.js` the link of the part being read gets `aria-current="true"`. The links point at the headings of the page, as `href="#install"`; nothing else is needed. At the foot of the page the last one is current.
