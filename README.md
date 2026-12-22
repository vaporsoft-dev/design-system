# Vaporsoft design system 仮想

The clean-room design system behind [vaporsoft.dev](https://vaporsoft.dev): tokens, CSS, every component, the icon set and the design docs, shown live in Storybook in light and dark.

**Storybook:** https://vaporsoft-dev.github.io/design-system/

## What is here

| Folder | What it holds |
| --- | --- |
| `tokens/` | Colour, type, space and radius tokens as CSS variables and JSON |
| `css/` | `vaporsoft.css`, the component styles built from `css/src/`; `vaporsoft.min.css`, the same minified; `parts/`, core plus one file per component. Load after the tokens |
| `js/` | `vaporsoft.js`, the behaviour layer that makes the controls respond |
| `components/` | One folder per component: `snippet.html` (the markup to copy), `preview.html` (the showcase) and `README.md` (how to use it). `index.json` lists them all |
| `icons/` | 484 icons as SVG in light and dark sets, with a browser page |
| `docs/` | The design, icon, layout and code window guides |
| `stories/`, `.storybook/` | The Storybook setup. Stories are generated from `components/` |

## Use it

Pin a page to one version: every link names a commit, so changes here reach a site only when its links change. **Start here / Pin a version** in Storybook has the links and a bare starter page for the latest commit.

```html
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/tokens/tokens.css">
<link rel="stylesheet" href="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/vaporsoft.min.css">
<script src="https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/js/vaporsoft.js" defer></script>
```

Then copy each component's snippet from Storybook (Code view) or from `components/<Name>/snippet.html`. More in `docs/USING.md`.

## Work on it

```sh
npm install
npm run storybook        # http://localhost:6006
npm run build-storybook  # static site in storybook-static/
npm run check            # sections.json, generated files and snippets are in order
```

Edit a component in `components/<Name>/`. The stories regenerate on every run, ordered by `scripts/sections.json`.

## Releases

Every push to `main` runs `.github/workflows/ci.yml`: it builds and checks the system, redeploys Storybook and publishes the packages. There are no git tags before 1.0, so each push gets the version `0.<minor>.<commit count>` from `scripts/version.mjs` (major and minor come from `package.json`). Each run also keeps every package it built, under one version, as a download on the run's page.

Tags and GitHub releases are switched off until 1.0. When `package.json` says `1.0.0`, every version also gets a `v<version>` tag and a release with its packages.

Publishing turns on per registry once it is set up in the repository's Actions settings:

| Registry | Set up |
| --- | --- |
| npm (`@vaporsoft/design-system`) | Secret `NPM_TOKEN`, or trusted publishing on npmjs.com for `ci.yml` plus variable `NPM_TRUSTED_PUBLISHING` = `true` |
