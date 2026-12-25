# The windows and their parts in one place

What a window can look like and hold is said once, here. Four things read it: the pages of AppWindow, WindowChrome and ChromeParts, the title bars of the page examples, the **Window explorer** in Storybook, and the check that nothing is missing.

| File | What it has |
| --- | --- |
| `parts.js` | `PARTS`: each part with its name, the components it is made of, its markup in each form, settings and XAML. `GROUPS`: their headings. |
| `chromes.js` | `CHROMES`: each window with its name, its settings and its layout: which part stands where, in which form. `STATES`: the states of a window. |
| `samples.js` | `APPS`: the apps shown in the windows. |
| `build.mjs` | Writes the pages, and `glyphs.json` with the icons that the parts use. `npm run windows`, also part of `npm run generate`. |
| `check.mjs` | Draws every part in every window, and compares the lists with the CSS and with the controls of the apps. Part of `npm run check`. |

The explorer (`stories/window-explorer.js`) names no window, part, setting or state. It makes its controls from these lists, so it never has to change with them.

## Add a part

1. Add an entry to `PARTS` in `parts.js`: `group`, `name`, `note`, `is` (the components it is made of), `mark` (a selector that finds it), `draw` (its markup, for each of its `forms`), and `xaml` or `prop` for the apps. A setting goes in `options`: `{ on: { label: 'Pinned', at: true } }` makes a switch, `{ value: { label: 'Done', at: 62, min: 0, max: 100 } }` a slider.
2. Use a component of the system as it is. What it needs only in a window goes in part 3 of `css/src/70-chrome.css`.
3. Run `npm run generate`.

It now stands in the explorer, in all windows, and on the page of ChromeParts. A window that gives it no place of its own puts it before the More key; name it in the `layout` of a window in `chromes.js` to put it somewhere else, or to give it another form. To have it leave a narrow bar before others do, add its class to `VW_GIVE` in `js/vaporsoft.js`; without that it goes last.

For the apps, add the control to `scripts/xaml/kit.mjs` with `web: 'ChromeParts'` and draw it in `platforms/xaml/shared/ChromeParts.cs`. `npm run check` says so when only one side has it.

## Add or change a window

1. Add an entry to `CHROMES` in `chromes.js`: its names, the parts it shows on the pages, its `settings`, and `layout`, which puts the parts in their places.
2. Add `.vw--<key>`, a grid of the parts of the frame, and `.vc--<key>` for its bar to part 5 of `css/src/70-chrome.css`, and its small form to part 6.
3. For the apps, add its name to `WindowLook` in `scripts/xaml/kit.mjs` and a record to `platforms/xaml/shared/ChromeLook.cs`: its sizes, and a `RowPlan` for each row and column with the parts in it. A new kind of place also needs a branch in `VsWindowStage.cs`.
4. Run `npm run generate`.

A setting of a window is a class of its frame (`cls`) or other window keys (`keys`), and `xaml` is the property of `AppWindow` that does the same.
