# StatusIndicator

A 7 px dot always paired with a word, so the state never rests on colour alone. Green for running or open, gold for waiting or prerelease, vermilion for failed or closed, indigo for information, grey for idle. A live pulse (`.dot.live`) marks something updating right now; it stops under reduced motion.

- **Use it for** the state of a device, a service or a row, with a word.
- **Not for** a label that never changes; use Badge.

## Live styles

Put the class on `.stat`; the dot keeps its status colour.

| Class | Look | When to use |
| --- | --- | --- |
| `.stat` with `.dot.live` | a square ring grows from the dot and fades | the default for live data |
| `.stat.sv-blink` | the dot switches on and off | recording, broadcasting |
| `.stat.sv-breathe` | the dot fades down and back | syncing, background work |
| `.stat.sv-sweep` | three squares in a row, the lit one steps along | scanning, polling devices |
