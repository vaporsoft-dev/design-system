# MotionSets

Every product picks **one** set and uses it everywhere, so busy, done, error and enter feel like one hand. All four respect `prefers-reduced-motion`: travel stops and only the colour change stays.

- **Use it for** giving busy, done and error one manner across a product.
- **Not for** mixing two sets in one product.

| Set | Busy | Done | Error | Enter | Fits |
| --- | --- | --- | --- | --- | --- |
| Loom 仮 | the nine squares fill in reading order, 2.4 s | the 済 seal stamps in, 220 ms | one 2 px nudge left and back | rises 8 px, 200 ms | NFTY, the site |
| Scan 走 | a 2 px line sweeps the bottom edge, 1.4 s | a line draws under the label | the frame flashes danger once | wipes in from the left | Kata, Akira, consoles |
| Ticks 点 | three 3 px squares step, 0.9 s | a check ticks on | the mark blinks twice | types in | text-heavy places |
| Quiet 静 | the label breathes 55–100% | fades in | holds still, colour only | fades in, 160 ms | settings, dense tools |

**Busy links** never wave or wobble. Loom and scan run a short carmine segment along the 1 px underline, ticks add three dots after the text, quiet breathes the text. Busy controls keep their size, and `aria-busy="true"` goes on the control, not on the page.

The sets are the short list. Each type also has its own styles (hover, copy, skeleton, live status, enter and leave, pages); the index is in the Motion notes.
