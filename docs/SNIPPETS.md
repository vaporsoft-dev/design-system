# Snippets

Every component that a page can use has a `snippet.html` beside its `preview.html`. The preview is the showcase: every variant, size and state, with captions. The snippet is what you copy: one plain instance of the component, ready to paste into a page that loads the system.

Storybook shows the snippet as the default code for each component. The full showcase source is one click away.

## What a snippet holds

- One instance of the component, in its default variant and at rest. Variants, sizes and states are listed in the component's notes.
- Only the classes and attributes the component needs to look and work, including the ARIA it needs to be accessible.
- The right element for the job: `<button type="button">` for an action, `<a href>` for navigation, `<label>` and `<input>` for a field.
- Short, neutral text such as Save, Title, Name or Label.
- A part that opens, such as a menu or a drawer, comes with the button that opens it, and is `hidden` until then.
- An icon only where the component needs one, drawn as the house inline SVG.

## What a snippet never holds

- Showcase markup: the specimen frame, chapter header, captions, grids or rows that only lay out the card.
- Demo state classes such as `is-hover`, `is-focus` or `is-active`.
- Inline styles, apart from custom properties a component reads (for example `style="--v:40%"`).
- Ids, unless a label and its control need one to point at each other.
- `data-theme`, scripts or comments.
- Product names, people, file names or other copy from the showcase.

A snippet renders exactly like the default instance in the showcase when the page loads `tokens.css`, `vaporsoft.css` and `vaporsoft.js`.

## No snippet

Section covers, the page examples and pure reference cards (palettes, scales, icon construction rules) have nothing to copy, so they have no snippet. `scripts/snippet-skip.json` lists each one with the reason. Storybook shows their showcase source instead.

## Checking

`npm run check` runs `scripts/check-snippets.mjs`, which fails if a component has neither a snippet nor a skip entry, or if a snippet breaks a rule above or uses a class the stylesheet doesn't define.
