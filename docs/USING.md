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

## 5. Let it respond

`js/vaporsoft.js` runs the components by itself, also the ones you add to the page later. The README of a component says what it does.

**A part that opens** needs a button with `aria-haspopup` and the part, `hidden`, right after it. Give the part an `id` and the button `aria-controls` when they stand apart.

```html
<button class="btn" type="button" aria-haspopup="menu" aria-expanded="false">Actions</button>
<div class="mnu" role="menu" aria-label="Actions" hidden>…</div>
```

| Part | How it opens | From code |
| --- | --- | --- |
| Menu | `aria-haspopup="menu"`, or `data-menu="id"` on an area for the other mouse button | `vsPop.open(menu, button)` |
| Popover, DatePicker | `aria-haspopup="dialog"` | `vsPop.open(popover, button)` |
| Dialog, Drawer | `aria-haspopup="dialog"` | `vsDialog.open(dialog)` |
| CommandPalette | `data-keys="Ctrl K"` on it, or `aria-haspopup="dialog"` | `vsPalette.open(palette)` |
| Tooltip | `data-tip="Copy"` on the control | |
| HoverCard | `data-card="id"` on the link | |
| Toast, Notice | | `vsToast.show('Copied')` |

**Values.** Every control sends `change` when a person changes it, and a slider `input` on the way. `vsValue.get(el)` and `vsValue.set(el, value)` read and set the ones that are not an `<input>`.

**Forms.** Inside a `<form>` each of them is sent with the other fields, under its `data-name`:

```html
<form action="/settings" method="post">
  <span class="swi on" role="switch" aria-checked="true" aria-label="Updates" tabindex="0" data-name="updates"></span>
  <button class="btn p" type="submit">Save</button>
</form>
```

`new FormData(form)` has them too, and a reset takes them back.

## 6. Draw an icon

Every glyph is in one file, by name. Use the `-16` drawing up to 20 px. The file must come from the same site as the page.

```html
<svg class="i" aria-hidden="true"><use href="node_modules/@vaporsoft-dev/design-system/icons/glyphs.svg#search-16"/></svg>
```

From a CDN, paste the SVG of `icons/glyphs/current/<group>/<name>-16.svg` into the page instead.

## 7. Check a page

```sh
npx vaporsoft-check src
```

It names every class and icon that does not exist, every stylesheet that is missing, and fonts, colours and corners that are set by hand.

## For agents and tools

- `agent/llms.txt`: the guide. How to set up, the rules, and which component is for what. That of the last released version is also at `https://www.vaporsoft.dev/design-system/llms.txt`.
- `agent/index.json`: every component on one line, with its purpose, classes or properties and an example, and every icon with words to search by.
- `agent/recipes/`: whole screens that work, for the web and for Avalonia.
- `tokens/tokens.json`: the tokens as data.

## Running this Storybook locally

```sh
npm install
npm run storybook
```

`npm run build-storybook` writes the static site to `storybook-static/`.
