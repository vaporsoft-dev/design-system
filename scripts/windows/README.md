# Windows: the chromes and parts in one place

What a window can look like and hold is said once, here. Four things read it: the pages of AppWindow, WindowChrome and ChromeParts, the title bars of the page examples, the **Window explorer** in Storybook, and the check that nothing is missing.

| File | What it has |
| --- | --- |
| `parts.js` | `PARTS`: each part with its name, markup, settings and XAML. `GROUPS`: their headings. |
| `chromes.js` | `CHROMES`: each chrome with its name and where its parts go. `STATES`: the states of a window. |
| `samples.js` | `APPS`: the apps shown in the windows. |
| `build.mjs` | Writes the pages, and `glyphs.json` with the icons that the parts use. `npm run windows`, also part of `npm run generate`. |
| `check.mjs` | Draws every part in every chrome, and compares the lists with the CSS and with the controls of the apps. Part of `npm run check`. |

The explorer (`stories/window-explorer.js`) names no chrome, part, setting or state. It makes its controls from these lists, so it never has to change with them.

## Add a part

1. Add an entry to `PARTS` in `parts.js`: `group`, `name`, `note`, `mark` (a selector that finds it), `draw` (its markup), and `xaml` or `prop` for the apps. A setting goes in `options`: `{ on: { label: 'Pinned', at: true } }` makes a switch, `{ value: { label: 'Done', at: 62, min: 0, max: 100 } }` a slider.
2. Style its class in `css/src/70-chrome.css` from the `--k-*` variables, so it takes the looks of every chrome.
3. Run `npm run generate`.

It now stands in the explorer, in all chromes, and on the page of ChromeParts. A chrome that gives it no place of its own puts it before the More key; name it in the `bar` of a chrome in `chromes.js` to put it somewhere else. To have it leave a narrow bar before others do, add its class to `VW_GIVE` in `js/vaporsoft.js`; without that it goes last.

For the apps, add the control to `scripts/xaml/kit.mjs` with `web: 'ChromeParts'` and draw it in `platforms/xaml/shared/ChromeParts.cs`. `npm run check` says so when only one side has it.

## Add or change a chrome

1. Add an entry to `CHROMES` in `chromes.js`: its names, the parts it shows on the pages, and `bar`, which says where they go.
2. Add `.vc--<key>` with its variables to `css/src/70-chrome.css`.
3. For the apps, add its name to `WindowLook` in `scripts/xaml/kit.mjs`, a record to `platforms/xaml/shared/ChromeSkin.cs`, and its order of parts to `VsTitleBar.cs`.
4. Run `npm run generate`.

A change of looks is a change of those variables and that record alone: the pages and the explorer follow.
