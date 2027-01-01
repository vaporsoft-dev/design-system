# StateMark

A mark for a state that still changes, in the place where a Seal will stand. It has the Seal's square and its lean of -4°, but one thin line, no hairline inside and no tint, so nobody takes it for a Seal.

- **Use it for** the state of one thing on its way to a Seal, such as a commit that waits for its checks.
- **Not for** a final state; use Seal. In a row or a list use StatusIndicator.

| Mark | Class | Reads | Use |
| --- | --- | --- | --- |
| 改 | `.seal.state.rev` | kai, revised | It was sealed and has changed since |
| 未 | `.seal.state` | mi, not yet | It isn't there yet, or something failed |
| 無 | `.seal.state` | mu, none | There is nothing that could be sealed |

- Sizes are the Seal's: `.sm` 24, 40 without a class, `.lg` 64.
- Say the state in words beside the mark, and give the mark the same words as its `aria-label`.
- The yellow of 改 is `warn` and the gray is `theme-mute`. There are no other colours.

## A change of state

The old mark lifts off, then the new one is stamped. Put the new mark right after the old one, in a box with `position: relative`, and take the old one out when the stamp has ended.

| Class | On | What it does |
| --- | --- | --- |
| `.lift` | the old mark | it rises 8 px and fades, in 140 ms, without taking room |
| `.stamp` | the new mark | it is stamped in 360 ms, once the old one has gone |

With reduced motion the old mark is gone at once and the new one stands there. Nothing moves when a page opens.
