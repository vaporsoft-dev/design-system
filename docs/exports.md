# Using it elsewhere

This system is written once (in `tokens.py`) and exported to the formats other tools read. The export bundle is the **vaporsoft-design-system.zip** next to this document in your files.

| File | Opens in | How |
| --- | --- | --- |
| `tokens/tokens.dtcg.json` | Style Dictionary 4, Penpot, any W3C Design Tokens reader | The W3C format. Dark values sit in `$extensions.mode.dark`. |
| `tokens/tokens.tokens-studio.json` | Figma (Tokens Studio plugin), Penpot | Three sets (core, light, dark) and two themes. |
| `tokens/tokens.css` | Any website | CSS variables with `light-dark()`, plus a fallback block; set `data-theme` on `html` to force one. |
| `tokens/tokens.scss` | Sass projects | Maps for both themes and a `vs-theme()` mixin. |
| `tokens/tailwind.preset.js` | Tailwind 3 | `presets: [require('./tailwind.preset.js')]`; colours resolve through tokens.css. |
| `tokens/vaporsoft.gpl` | GIMP, Inkscape, Krita | The palette, both themes. |
| `css/vaporsoft-components.css` | Any website | Every component in this system, prefixed `--vs-`. |
| `logos/*.svg`, `png/*.png`, `favicon.ico` | Anything | Light and dark, big and small. |
| `preview/index.html` | A browser | The full site preview. |
| `DESIGN.md` | Any editor or AI tool | This whole system as one markdown spec. |

## In a Claude canvas, deck or page

Point Claude at this design system by name ("use the Vaporsoft clean-room design system"). It reads this README and the component cards and builds with the same tokens and components.

## Building a site from it

1. Load `tokens.css`, then `vaporsoft-components.css`.
2. Add the Google Fonts link (Michroma, Space Grotesk, Inter, JetBrains Mono, Noto Sans JP).
3. Use the markup in each component card. The preview page shows them all assembled.
