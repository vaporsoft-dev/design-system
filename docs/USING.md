# Using the system

The Vaporsoft design system is plain HTML and CSS. Anything that can render a web page can use it: a site, an app shell, a generator, or an agent writing markup. For an Avalonia, WPF or WinUI app, see `platforms/xaml/README.md`.

It works in Chrome and Edge 111, Safari 16.2 and Firefox 121, or later.

## 1. Start a page

With npm:

```sh
npm install @vaporsoft-dev/design-system
```

```html
<link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/tokens/tokens.css">
<link rel="stylesheet" href="node_modules/@vaporsoft-dev/design-system/css/vaporsoft.min.css">
<script src="node_modules/@vaporsoft-dev/design-system/js/vaporsoft.js" defer></script>
```

Without npm, open **Start here / Pin a version**. It has the starter page: an empty page that loads one fixed version of the system and sets the theme. Copy it and build inside `<body>`.

Or put the three tags from that page in your own `<head>`. They look like this, with a commit in place of `<commit>`:

```html
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/tokens/tokens.css">
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/vaporsoft.min.css">
<script src="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/js/vaporsoft.js" defer></script>
```

The commit pins the page to one version, so changes to the system reach it only when you change the commit. The script makes the controls respond; leave it out for a page with nothing to click.

## 2. Pick a theme

Every component follows the `data-theme` attribute on `<html>`, or on any wrapper.

```html
<html data-theme="dark">
```

Use `light` or `dark`. A wrapper with its own `data-theme` switches only what is inside it, which is how the side by side view in this Storybook works.

## 3. Copy a component

Open a component and switch to **Code** or **Split**. The code shown first is the component's clean snippet: one plain instance, with nothing from the showcase around it, rendered live above the code. **Copy code** copies it. The **Showcase** tab beside it holds the full source of the card, with every variant.

The snippet is also in the repo as `components/<Name>/snippet.html`, beside its `README.md`. The rules every snippet follows are in `docs/SNIPPETS.md`.

## 4. Load only what a page uses

There are three ways to load the styles. All three look exactly the same.

- **`css/vaporsoft.min.css`:** every component, minified. The starter page uses this one.
- **`css/vaporsoft.css`:** the same rules as written, for reading and debugging.
- **`css/parts/`:** `core.min.css`, which every page needs, plus one file per component, such as `button.min.css` or `dialog.min.css`. Load `core.min.css` first, then the parts the page uses. A few components need nothing beyond the core and have no file. `npx vaporsoft-check page.html --css` prints the lines a page needs, and `css/parts/index.json` lists them for tools.

The fonts load by themselves from the `fonts` folder beside `css`, and only the ones a page shows.

```html
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/tokens/tokens.css">
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/parts/core.min.css">
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/parts/button.min.css">
```

## 5. Draw an icon

Every glyph is in one file, by name. Use the `-16` drawing up to 20 px. The file must come from the same site as the page.

```html
<svg class="i" aria-hidden="true"><use href="node_modules/@vaporsoft-dev/design-system/icons/glyphs.svg#search-16"/></svg>
```

From a CDN, paste the SVG of `icons/glyphs/current/<group>/<name>-16.svg` into the page instead.

## 6. Check a page

```sh
npx vaporsoft-check src
```

It names every class and icon that does not exist, every stylesheet that is missing, and fonts, colours and corners that are set by hand.

## For agents and tools

- `agent/llms.txt`: the guide. How to set up, the rules, and which component is for what. Also at `https://vaporsoft-dev.github.io/design-system/llms.txt`.
- `agent/index.json`: every component on one line, with its purpose, classes or properties and an example, and every icon with words to search by.
- `agent/recipes/`: whole screens that work, for the web and for Avalonia.
- `tokens/tokens.json`: the tokens as data.

## Running this Storybook locally

```sh
npm install
npm run storybook
```

`npm run build-storybook` writes the static site to `storybook-static/`.
