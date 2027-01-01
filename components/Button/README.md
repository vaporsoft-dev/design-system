# Button

Square buttons (2 px corners) with uppercase Space Grotesk labels and a 1 px hairline.

- **Use it for** an action on this page.
- **Not for** going to another page; use Link.

| Role | Class | Use |
| --- | --- | --- |
| Primary | `.btn.p` | carmine fill: the one thing to do on this view |
| Secondary | `.btn` | panel fill, strong hairline, ink on hover |
| Primary, idle | `.btn.p.idle` | outlined and quiet, with `disabled`: a main button that has nothing to do and fills a narrow panel, where a faded red block would shout |
| Ghost | `.btn.g` | text only: tertiary actions inside panels |
| Ink | `.btn.ink` | ink fill: the main action on a carmine or photo ground |
| Outline | `.btn.ol` | carmine hairline: a second brand action beside a primary |
| Danger | `.btn.d` | signal red, never carmine: things that cannot be undone |

**Sizes** share the control scale, so a button, a field and a select in one row line up: `xs` 24, `sm` 28, default 32, `lg` 40. Padding is half the height (8, 12, 16, 20), labels are 10, 11, 12 and 13 px, glyphs 12, 14, 16 and 16. `.ic` makes a square. Nothing is taller than 40; for touch, keep 40 and give the hit area 4 px of padding outside the frame.

**Busy** (`aria-busy="true"`): the button keeps its width and label and adds one of five motions from the Motion sets card: loom (default, `.bz-loom`), scan (`.bz-scan`), ticks (`.bz-tick`), fill (`.bz-fill`) or quiet (`.bz-quiet`). For a 12 px mark beside the label instead, use `.ld` with a `.spin` (four styles, in Loader).

**Busy styles run only while `.bz` is on.** Keep the style class on the button and add `.bz` with `aria-busy="true"` while it works (`vsMotion.state(btn, 'busy')` does both); at rest its loom or tick marks hide.

## Styles

Hover and press. Each works on every role, and keyboard focus shows the same as hover.

| Class | Look | When to use |
| --- | --- | --- |
| `.btn` | the frame turns ink; a press sets it down 1 px | the default |
| `.btn.sv-wipe` | a fill wipes in from the left: carmine on plain roles, ink on filled ones | marketing pages and calls to action |
| `.btn.sv-crop` | the frame gives way to four crop marks at the corners; filled roles open to a tint | specimen pages, the lab, portfolio |
| `.btn.sv-rule` | a 2 px rule draws along the bottom edge | dense toolbars and forms |
| `.btn.sv-lift` | rises 2 px with the lift shadow; a press sets it down | cards and tiles that act as buttons |

Done and error. Set `.is-done` or `.is-err` (`vsMotion.state(btn, 'done', 1600)`) and change the label.

| Class | Done | Error | When to use |
| --- | --- | --- | --- |
| `.btn` | frame and label turn ok, the check glyph draws | turns danger, nudges 2 px once | the default |
| `.btn.sv-stamp` | a 済 seal in the label stamps in (put `<span class="seal sm ok">済</span>` in it) | the frame flashes twice and holds | releases, sends, anything final |
| `.btn.sv-flash` | floods ok once, then settles to the tint | floods danger once | saves the person waits on |
| `.btn.sv-quiet` | colour crossfades slowly, nothing draws | colour only, no nudge | settings and dense tools |
