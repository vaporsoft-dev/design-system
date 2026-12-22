# Using the system

The Vaporsoft design system is plain HTML and CSS. Anything that can render a web page can use it: a site, an app shell, a generator, or an agent writing markup.

## 1. Start a page

Open **Start here / Pin a version**. It has the starter page: an empty page that loads one fixed version of the system and sets the theme. Copy it and build inside `<body>`.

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
- **`css/parts/`:** `core.min.css`, which every page needs, plus one file per component, such as `button.min.css` or `dialog.min.css`. Load `core.min.css` first, then the parts the page uses. `css/parts/index.json` lists each part's file and the other parts it needs (a dialog needs buttons), in the order to load them.

```html
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/tokens/tokens.css">
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/parts/core.min.css">
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/parts/button.min.css">
```

## For agents and tools

`components/index.json` lists every component with its section, id, one-line summary and the paths to its snippet, preview HTML and README. Read that first, then fetch only the snippets you need. `version.json` on the live site gives the commit to pin and the pinned links.

- Tokens as data: `tokens/tokens.json`
- Icons: `icons/` holds every glyph, file, folder, place and app icon as SVG, in light and dark sets. The rules for drawing new ones are in **Icons**.
- House rules: square corners, no pill or rounded selection, frames closed on all sides, square window controls, clean status colours. See **Design**.

## Running this Storybook locally

```sh
npm install
npm run storybook
```

`npm run build-storybook` writes the static site to `storybook-static/`.
