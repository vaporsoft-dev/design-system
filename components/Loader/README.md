# Loader

Four ways to say "working".

- **Use it for** a short wait without a measure.
- **Not for** content that is coming in; use Skeleton.
- **Loom loader** `.loom-ld`: nine squares fill with the logo's carmine in reading order, each from 1% to 100% before the next one starts. For waits over a second with no known length: opening a library, connecting.
- **Scan line** `.scan`: a 2 px track with a carmine sweep. Indeterminate progress under a label.
- **Spinner** `.spin`: 14 px, inside buttons only.
- **Caret** `.caret`: a blinking block for terminals and live input.

When the length is known, use Progress instead. Always pair a loader with a line of text that says what is happening.

## Styles

Each style keeps the default's markup and size; only the class changes.

| Class | Look | When to use |
| --- | --- | --- |
| `.loom-ld` | the squares fill one after another, left to right and row by row | the default for any wait with no known length |
| `.loom-ld.sv-weave` | the squares fill in the weave order and unravel; the centre is carmine | long jobs: builds, imports, first sync |
| `.loom-ld.sv-orbit` | four corner squares, the carmine one steps round | inline beside text, where nine squares are too busy |
| `.loom-ld.sv-rows` | an ink row passes down the frame round a carmine centre | scanning or reading: sensors, files, a library |
| `.spin` | a hairline square turns with one side lit | the default busy mark inside a button |
| `.spin.sv-quad` | a lit quarter steps round the square | dense toolbars; reads at 12 px without turning |
| `.spin.sv-fill` | the square fills from the bottom in three steps | saving and writing |
| `.spin.sv-dash` | a 4 px dash runs along a 2 px rail | text-heavy buttons, next to a label |
| `.scan` | a carmine sweep with a soft tail | the default indeterminate line under a label |
| `.scan.sv-shuttle` | a solid segment crosses and comes back, like the loom's shuttle | connecting, waiting on a reply |
| `.scan.sv-ticks` | a run of short dashes steps across | consoles and logs |
| `.scan.sv-wipe` | the line fills from the left and drains out to the right | uploads before their size is known |
| `.caret` | a blinking 8 × 16 block | terminals |
| `.caret.sv-bar` | a 2 px bar | text fields and editors |
| `.caret.sv-under` | an 8 × 2 underscore on the baseline | prompts and command lines |
| `.caret.sv-fade` | the block fades instead of blinking | calm places, long-open views |

Inside a filled button (`.btn.p`, `.btn.d`) every loom and spinner style turns white. The loop takes 2.4 s: 240 ms a square, then the full frame holds for 240 ms. Under reduced motion the loops stop and the mark rests in its first frame.
