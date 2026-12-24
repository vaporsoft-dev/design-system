# Motion

Motion shows where something came from, then gets out of the way. Every move below loops live.

- **Use it for** entering, leaving and changing pages.
- **Not for** motion for its own sake, or motion that keeps someone waiting.

| Token | Time | Use |
| --- | --- | --- |
| `dur-instant` | 80 ms | Press, toggle, copy tick |
| `dur-quick` | 140 ms | Hover, focus, tab underline |
| `dur-base` | 220 ms | Menus, tooltips, switches, drawers |
| `dur-slow` | 360 ms | Dialogs, toasts, the seal stamp |
| `dur-snap` | 600 ms | Section snap scroll |

Enter on `ease-out` `cubic-bezier(.2,.8,.2,1)`; move on `ease-std` `cubic-bezier(.6,0,.2,1)`. Leave faster than you came. Distances are short: 8 px for rises, 4% for scale. Under `prefers-reduced-motion`, every loop and transition stops and states change instantly.

**Brand moves.** The *seal stamp* (a hanko pressing down at -4°) marks something final: sent, released, verified. The *loom loader* fills a 3 × 3 frame with the logo's carmine, one square at a time in reading order. The *scan line* is the clean-room's indeterminate progress.

## Animation types and their styles

Every kind of motion has a default and at least two more styles. Pick one style per type for a product and keep it everywhere. A style is a second class on the component (`sv-` on its root); the `mo-` utilities go on any element.

| Type | Default | Other styles | Lives in |
| --- | --- | --- | --- |
| Waiting, length unknown | `.loom-ld` fills square by square | `.sv-weave`, `.sv-orbit`, `.sv-rows` (orbit, dots, page rail and splash in LoaderKit) | Loader |
| Busy inside a button | `.spin` turning square | `.spin.sv-quad`, `.sv-fill`, `.sv-dash` | Loader |
| Busy button | `.bz.bz-loom` | `.bz-scan`, `.bz-tick`, `.bz-fill`, `.bz-quiet` | Button, MotionSets |
| Determinate bar | `.pbar` | `.sv-rail`, `.sv-seg`, `.sv-tick`, `.sv-frame` | Progress |
| Indeterminate bar | `.scan` sweep | `.sv-shuttle`, `.sv-ticks`, `.sv-wipe`; `.pbar.ind` on any track style | Loader, Progress |
| Skeleton | `.sk` shimmer | `.sv-pulse`, `.sv-wipe`, `.sv-hatch` | Skeleton |
| Button hover and press | the frame turns ink | `.btn.sv-wipe`, `.sv-crop`, `.sv-rule`, `.sv-lift` | Button |
| Button done and error | `.is-done` check draws, `.is-err` nudges once | `.btn.sv-stamp`, `.sv-flash`, `.sv-quiet` | Button |
| Copied | `.copy.done` label and glyph swap | `.sv-flash`, `.sv-stamp`, `.sv-tick` | CopyButton |
| Live status | `.dot.live` square pulse | `.stat.sv-blink`, `.sv-breathe`, `.sv-sweep` | StatusIndicator |
| Caret | `.caret` block | `.sv-bar`, `.sv-under`, `.sv-fade` | Loader |
| Typing | `.ld5-dots` hop | `.sv-step`, `.sv-fade` | LoaderKit |
| Number change | `.mk-cnt` odometer | `.mk-num` counts, `.mk-num.sv-roll`, `.mk-num.sv-flash` | MotionKit |
| Enter and leave (dialogs, drawers, popovers, menus, toasts, tooltips, hover cards, notices) | `.mo-fade` | `.mo-rise`, `.mo-drop`, `.mo-scale`, `.mo-wipe`, `.mo-slide` | Motion |
| Page and section | a cut, no class | `.mo-cross`, `.mo-shift`, `.mo-curtain`, `.mo-stack` | Motion |
| Theme change-over | instant | `.sv-fade`, `.sv-sweep`, `.sv-open` on `[data-theme-switch]` | ThemeToggle |
| One set for busy, done, error and enter | Loom | Scan, Ticks, Quiet | MotionSets |

## Enter and leave

| Class | Enter | Leave | Use |
| --- | --- | --- | --- |
| `.mo-fade` | fades in, base | fades out, quick | tooltips, scrims |
| `.mo-rise` | rises 8 px and fades in, base | drops 4 px and fades, quick | toasts, hover cards |
| `.mo-drop` | drops 8 px from above, base | lifts 4 px and fades, quick | menus and popovers under their trigger |
| `.mo-scale` | grows from 96%, slow; `--mo-origin` sets where from | shrinks to 98%, quick | dialogs, popovers from a point |
| `.mo-wipe` | wipes in from the left, slow | wipes out to the right, base | notices, banners, inline panels |
| `.mo-slide` | slides in from the right edge, base; `.mo-l` from the left | slides back out, quick | drawers and side sheets |

The enter plays whenever the element is shown: `hidden` removed, `display` changed or the element inserted. The leave needs a moment before the element goes, so `js/vaporsoft.js` does it: `vsMotion.leave(el)` adds `.mo-out`, waits for the animation and then sets `hidden`; `vsMotion.enter(el)` shows it again. A button with `data-mo-close` closes the nearest element with a `mo-` class, and the Dismiss buttons of notices and toasts use the leave when the box has one. The classes move with `translate` and `scale`, so a component's own `transform` (a centred dialog, a pinned toast) is kept.

## Page and section transitions

Put the class on each page or section and stack them in `.mo-pages`, so the old one can leave while the new one enters; show the new one and call `vsMotion.leave(old)`.

| Class | Look | Use |
| --- | --- | --- |
| no class | a cut | the default; most pages |
| `.mo-cross` | the new page fades in over the old one, which fades out | tabs of one document, settings panes |
| `.mo-shift` | the new page comes in 24 px from the right, the old leaves to the left; `.mo-back` reverses | steps and wizards |
| `.mo-curtain` | the new page is drawn down over the old one from the top edge | switching products or workspaces |
| `.mo-stack` | the new page rises over the old one, which sinks and dims | opening a detail from a list |

Under `prefers-reduced-motion` every `mo-` class becomes a plain fade, so things still arrive and leave, without travel.

`[data-mo-loop]` replays a change every 2.8 s; the cards use it to show the styles moving. Pages don't need it.
