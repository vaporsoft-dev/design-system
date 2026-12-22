# Using the system

The Vaporsoft design system is plain HTML and CSS. Anything that can render a web page can use it: a site, an app shell, a generator, or an agent writing markup.

## 1. Load the CSS

Load the tokens first, then the components.

```html
<link rel="stylesheet" href="https://vaporsoft-dev.github.io/design-system/tokens/tokens.css">
<link rel="stylesheet" href="https://vaporsoft-dev.github.io/design-system/css/vaporsoft.css">
```

To make the controls respond to clicks, add the behaviour script too:

```html
<script src="https://vaporsoft-dev.github.io/design-system/js/vaporsoft.js" defer></script>
```

Or copy `tokens/tokens.css` and `css/vaporsoft.css` from this repo into your project.

## 2. Pick a theme

Every component follows the `data-theme` attribute on `<html>`, or on any wrapper.

```html
<html data-theme="dark">
```

Use `light` or `dark`. A wrapper with its own `data-theme` switches only what is inside it, which is how the side by side view in this Storybook works.

## 3. Copy a component

Open a component here, switch to its **Docs** tab, and copy the HTML from the preview, or take it straight from `components/<Name>/preview.html`. Its `README.md` sits beside it with the rules for using it.

## For agents and tools

`components/index.json` lists every component with its section, id, one-line summary and the paths to its preview HTML and README. Read that first, then fetch only the components you need.

- Tokens as data: `tokens/tokens.json`
- Icons: `icons/` holds every glyph, file, folder, place and app icon as SVG, in light and dark sets. The rules for drawing new ones are in **Icons**.
- House rules: square corners, no pill or rounded selection, frames closed on all sides, square window controls, clean status colours. See **Design**.

## Running this Storybook locally

```sh
npm install
npm run storybook
```

`npm run build-storybook` writes the static site to `storybook-static/`.
