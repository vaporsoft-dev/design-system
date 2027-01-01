# Vaporsoft for VS Code

What an extension for VS Code needs beside the web files of this package. All of it is under `@vaporsoft-dev/design-system/vscode/`.

| File | What it is |
| --- | --- |
| `vscode.css` | Gives the names of this system, such as `--ink` and `--line`, the colours of the theme that is on |
| `editor-badge.json` | The numbers and colours of the [EditorBadge](../../components/EditorBadge/README.md), for `createTextEditorDecorationType` |
| `marks.woff` | 検, 改, 未 and 無 as an icon font of one colour, for the status bar and lists |
| `marks.json` | The character of each mark in that font: `ken`, `kai`, `mi`, `mu` |
| `kiwame.svg` | The icon of [Kiwame](../../components/ProductMark/README.md) for the bar at the side: 極 in one colour, 24 px. VS Code gives it the colour of the theme |
| `kiwame.png` | Its mark at 256 px, for the list of extensions |

## A panel

A panel is a web page, so its parts are the web components. Load the styles in this order, and only the parts it uses:

1. `tokens/tokens.css`
2. `css/parts/core.min.css`, then the parts, as `css/parts/index.json` lists them
3. `vscode/vscode.css`

- Set `data-theme` on `<html>` to `light` or `dark`, and change it when the theme changes. VS Code says which one it is in the class of `<body>`: `vscode-light`, `vscode-dark`, `vscode-high-contrast` or `vscode-high-contrast-light`.
- Text, lines, grounds and buttons then follow every theme. The Seal and the StateMark keep the colours of this system.
- A main button that has nothing to do is `.btn.p.idle` with `disabled`.

## The marks

In `package.json` of the extension, with the font copied into it:

```json
"icons": {
  "kiwame-ken": { "description": "Sealed", "default": { "fontPath": "media/marks.woff", "fontCharacter": "\\E001" } }
}
```

`$(kiwame-ken)` then works wherever VS Code takes an icon. The font is made by `npm run vscode` from the outlines in `scripts/vscode/marks.json`. They are cut from Noto Sans JP, so the font is under the SIL Open Font License 1.1, like those in `fonts/`.
