# Vaporsoft design system 仮想

The clean-room design system behind [vaporsoft.dev](https://vaporsoft.dev): tokens, CSS, every component, the icon set and the design docs, shown live in Storybook in light and dark.

**Storybook:** https://vaporsoft-dev.github.io/design-system/

## What is here

| Folder | What it holds |
| --- | --- |
| `tokens/` | Colour, type, space and radius tokens as CSS variables and JSON |
| `css/` | `vaporsoft.css`, the component styles, built from `css/src/`. Load it after the tokens |
| `js/` | `vaporsoft.js`, the behaviour layer that makes the controls respond |
| `components/` | One folder per component: `preview.html` (the markup) and `README.md` (how to use it). `index.json` lists them all |
| `icons/` | 484 icons as SVG in light and dark sets, with a browser page |
| `docs/` | The design, icon, layout and code window guides |
| `stories/`, `.storybook/` | The Storybook setup. Stories are generated from `components/` |

## Use it

```html
<link rel="stylesheet" href="https://vaporsoft-dev.github.io/design-system/tokens/tokens.css">
<link rel="stylesheet" href="https://vaporsoft-dev.github.io/design-system/css/vaporsoft.css">
<script src="https://vaporsoft-dev.github.io/design-system/js/vaporsoft.js" defer></script>
<html data-theme="dark">
```

Then copy any component's HTML from Storybook or from `components/<Name>/preview.html`. More in `docs/USING.md`.

## Work on it

```sh
npm install
npm run storybook        # http://localhost:6006
npm run build-storybook  # static site in storybook-static/
```

Edit a component in `components/<Name>/`. The stories regenerate on every run, ordered by `scripts/sections.json`.
