# LoaderKit

Pick by what you know. If you know nothing about time, use an indeterminate form (loom, orbit, scan, dots). If you know the stage, use stages. If you know the amount, show the number.

| Form | Use |
| --- | --- |
| Loom loader (3, 4, 6 px) | the brand default for unknown waits over 400 ms |
| Orbit | four squares circling a square; inline, beside text |
| Scan | indeterminate bar under a field or a card |
| Page rail | 2 px carmine rail at the top of the window while a page loads |
| Determinate bar | known amount, with label, percent and time left |
| Segments | 20 squares, for steps you can count |
| Frame | the square equivalent of a ring: progress runs round a 48 px frame |
| Stages | named steps with the current one pulsing |
| Upload list | one bar per file with its type badge |
| Typing dots | three squares, for "someone is writing" |
| Countdown | a draining bar with the seconds left before a retry |
| Skeleton | shimmer blocks in the shape of the content |
| Splash | the 仮想 mark over the loom, for app start |

Never spin for more than 10 s without saying what is happening.

## Typing dots

| Class | Look | When to use |
| --- | --- | --- |
| `.ld5-dots` | each square hops 3 px once in turn | the default for someone writing |
| `.ld5-dots.sv-step` | one square is lit at a time, nothing moves | dense chat lists |
| `.ld5-dots.sv-fade` | the squares brighten in turn | quiet places; it also reads under reduced motion |
