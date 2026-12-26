# DatePicker

A month grid with mono numbers and a carmine ring on today. The picked day is filled carmine; a range fills its days with the tint. The time list sits beside it in 15-minute steps. Always accept typed dates too, and show the format in the hint ("21 Dec 2026").

- **Use it for** a day, a time or a range of days.
- **Not for** a birthday or another far date; use TextField.

## Behaviour

`js/vaporsoft.js` writes the days, so the head with its two buttons and an empty `.cal-g` are enough. It opens on the picked day, or on today.

| Attribute | What it does |
| --- | --- |
| `data-value` | The day, as `2026-12-21`. With `data-range`, two: `2026-12-14/2026-12-18`. |
| `data-range` | Picks the first and the last day. |
| `data-min`, `data-max` | The first and last day that can be picked. |
| `data-name` | The name it is sent under in a form. |

- The arrows move by days and weeks, Page Up and Page Down by months, Home and End to the ends of the week. Enter picks.
- `change` says that a day was picked, `vsValue.get(el)` gives it as `2026-12-21`.
- **In a text field:** put a button with `aria-haspopup="dialog"` last in the `.iw` and the `.cal`, `hidden`, right after the `.iw`. A pick fills the field and closes the calendar. The field takes `21 Dec 2026`, `Dec 21, 2026`, `21.12.2026` and `2026-12-21`. It refuses `3/4/2026`, because nobody knows which one is the month.
- **Times:** an empty `.tlist` lists them. `data-step` is in minutes (15), `data-from` and `data-to` are the first and last, `data-value` is the picked one, as `09:30`. `data-clock="12"` writes 9:30 AM and keeps the value as `09:30`.

```html
<div class="tlist" data-from="09:00" data-to="17:00" data-value="09:30" aria-label="Start"></div>
```
