# Notes for agents working in this repo

- This is the Vaporsoft clean-room design system. Components are plain HTML and CSS; Storybook only displays them.
- Source of truth for a component is `components/<Name>/preview.html` and its `README.md`. Never edit `stories/generated/`; run `npm run generate`.
- Section and sidebar order live in `scripts/sections.json`. Every component must appear there exactly once.
- Themes come from `data-theme` on `<html>` or a wrapper (`light`, `dark`). Every change must work in both.
- House rules: square corners, no pill or rounded selection, frames closed on all sides, square window controls, clean status accents, no orange, yellow, green or blue as decoration.
- Icons follow `docs/ICONS.md`: 24 grid, 2 px padding, one stroke weight, square caps, mitred joins, separate light and dark sets.
- Check `npm run build-storybook` passes before opening a pull request.
