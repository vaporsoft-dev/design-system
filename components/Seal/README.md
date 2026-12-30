# Seal

The one warm gesture in a sterile system. A seal is a 2 px carmine square with an inner hairline, turned -4°, holding one or two kanji. It marks something final, never something in progress.

- **Use it for** a final state, once on a view: done, released, verified.
- **Not for** a state that changes; use StateMark for a mark of its own, or StatusIndicator in a row.

| Seal | Reads | Use |
| --- | --- | --- |
| 済 | sumi, done | A send, an export, a payment that went through |
| 版 | han, edition | A published release |
| 検 | ken, inspected | Verified checksum, passed review |
| 新 | shin, new | First release of a product (once) |
| 仮想 | kasō, virtual | The studio mark, vertical, on brand pieces |

Sizes 24 (inline with text), 40 (cards, toasts), 64 (success screens). Stamp it in with `.stamp` (360 ms). When it takes the place of another mark, that one lifts off first with `.lift` (140 ms): see StateMark. Never more than one seal on screen; never on errors.
