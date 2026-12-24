# Changelog

Every package (npm `@vaporsoft-dev/design-system`, NuGet `Vaporsoft.DesignSystem.Wpf` and `Vaporsoft.DesignSystem.Avalonia`) shares one version, the one in `package.json`, tagged `v<version>` when released. Each change that raises the version adds its lines under that version's heading (see README, Versions).

## 0.0.3-alpha

**Breaking if you copy the CSS files by hand:** the stylesheet now loads its fonts from the package's `fonts` folder instead of Google Fonts. Copy `fonts` next to `css`, or the text falls back to the system's fonts. Pages that load the stylesheet from npm or a CDN need no change.

- The fonts are in the packages. WPF and Avalonia apps get Michroma, Space Grotesk, Inter, JetBrains Mono and Noto Sans JP (kana and the 2,965 kanji of JIS level 1) with nothing to set up. The fonts are under the SIL Open Font License 1.1.
- Fixed `Vaporsoft.Controls.xaml` on WPF, which did not load at all: two styles had the key `Vs.sel`. A button that looks like a select is now `Vs.sel-button` (`Button.sel-button` on Avalonia).
- Fixed the focus ring on Avalonia, which was cut off around every control and so did not show on buttons.
- Check boxes on WPF and Avalonia draw their check mark and have a mixed state. Check boxes, radio buttons and switches show the focus ring around the box, and keep no gap when they have no label.
- The Avalonia select no longer paints a second background behind the selected item, and sits in the middle of its row.
- Tabs in a Studio title bar on Avalonia use the ink bar's own colours in both themes.
- Lines in the converted `CodeBlock` and `Terminal` snippets stay on one line.
- Glyphs are sharp at 16 px: 65 were redrawn, and each has its own 16 px drawing on the pixel grid.
- New glyphs: `motherboard`, `firmware`, `desktop-computer`, `partition`, `storage-volume`, `ethernet-port`, `windows`, `macos` and `linux`.
- App and tray icons as `.png` and `.ico` files in `icons/apps`. Akira's mark is 彰.
- New checks: `npm run check:xaml` tests the Avalonia controls, `npm run check:wpf` opens every WPF snippet (Windows). The other checks now run on Windows and macOS as well as Linux.

## 0.0.2-alpha

- Fixed the release run's npm step, which read the package file's path as a GitHub repository. This is the first full version on npm; 0.0.1-alpha is on NuGet only.

## 0.0.1-alpha

First release of the Vaporsoft clean-room design system.

- Tokens, `vaporsoft.css`, `vaporsoft.min.css` and one CSS part per component, with `vaporsoft.js` for the controls.
- Every component with a copyable snippet, a bare starter page and commit-pinned links.
- The icon and glyph sets in light and dark.
- WPF and Avalonia resources generated from the same tokens, with the snippets converted to XAML.
- Releases: one hand-set version checked in CI, a `v<version>` tag per release, npm and NuGet published with trusted publishing.
- MIT license, in the repo and in the npm and NuGet packages.
- The npm package is `@vaporsoft-dev/design-system`, matching the GitHub organization; the `@vaporsoft` name on npm belongs to someone else.

## 0.0.0-alpha

Starting point. Reserves the package name on npm so its trusted publisher can be set.
