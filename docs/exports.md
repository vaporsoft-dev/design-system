# Using it elsewhere

The tokens, styles and icons are plain files, so other tools can read them.

| File | For | What it holds |
| --- | --- | --- |
| `tokens/tokens.css` | Any website | The tokens as CSS variables. `data-theme` on `<html>`, or on a wrapper, picks light or dark. |
| `tokens/tokens.json` | Scripts and other tools | The same tokens as data, with both themes. `ref` names the colour that another one points to, for a theme of an editor or a terminal. |
| `css/vaporsoft.min.css`, `css/parts/` | Any website | Every component, or one file per component. |
| `icons/` | Any tool that opens SVG | Glyphs in the text colour, and in ink and paper for design tools; file, folder, place and app icons in light and dark. |
| `icons/glyphs.svg` | Websites | Every glyph in one file, drawn by name. |
| `icons/apps/ico`, `icons/apps/png` | Installers and desktop apps | App and tray icons. |
| `platforms/xaml/` | WPF, WinUI 3 and Avalonia | The tokens, icons and controls in XAML. Each has a NuGet package. |
| `platforms/vscode/` | Extensions for VS Code | The theme's colours under the names of this system, the numbers of the EditorBadge, and the four marks of a commit as an icon font. |
| `agent/llms.txt`, `agent/index.json` | AI agents | A short guide, and every component and icon as data. |
