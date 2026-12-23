# Changelog

Every package (npm `@vaporsoft/design-system`, NuGet `Vaporsoft.DesignSystem.Wpf` and `Vaporsoft.DesignSystem.Avalonia`) shares one version, the one in `package.json`, tagged `v<version>` when released. Each change that raises the version adds its lines under that version's heading (see README, Versions).

## 0.0.1-alpha

First release of the Vaporsoft clean-room design system.

- Tokens, `vaporsoft.css`, `vaporsoft.min.css` and one CSS part per component, with `vaporsoft.js` for the controls.
- Every component with a copyable snippet, a bare starter page and commit-pinned links.
- The icon and glyph sets in light and dark.
- WPF and Avalonia resources generated from the same tokens, with the snippets converted to XAML.
- Releases: one hand-set version checked in CI, a `v<version>` tag per release, npm and NuGet published with trusted publishing.
- MIT license, in the repo and in the npm and NuGet packages.

## 0.0.0-alpha

Starting point. Reserves the package name on npm so its trusted publisher can be set.
