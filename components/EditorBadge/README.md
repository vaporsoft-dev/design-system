# EditorBadge

Marks one word in a line of code, such as TODO in a comment. It has the size and the font of the code around it, and its line and inside take no room, so no letter moves.

- **Use it for** a word in a comment that somebody should find again.
- **Not for** a label in a page or a list; use Badge.

| Class | Look | Use |
| --- | --- | --- |
| `.editor-badge` | yellow, `warn` | TODO |
| `.editor-badge.blue` | `info` | FIX |
| `.editor-badge.green` | `ok` | a word that says something is done |
| `.editor-badge.red` | `danger` | a word for something broken |
| `.editor-badge.carmine` | `carmine` | a word of the brand |
| `.editor-badge.gray` | `theme-mute` | a word that can wait |
| `.editor-badge.ink` | `code-ink` | a word without a colour |

The classes have the names that `editor-badge.json` gives the colours. These colours carry a meaning, which is why yellow, blue and green are allowed here: the colour of a word tells it from the others while you scroll. The word itself says the same, so nothing rests on colour alone.

## Forms

| Class | Look |
| --- | --- |
| `.editor-badge` | a line of 1 px, and the same colour inside at 14% (12% in light) |
| `.editor-badge.out` | the line only |
| `.editor-badge.sol` | filled, with the text in the colour of the ground |
| `.editor-badge.txt` | the text only |
| `.editor-badge.soft` | corners of 4 px in place of 2 |
| `.editor-badge.mini` | 16 px, with the first letter of the word: the icon of its row in a list. Hide it with `aria-hidden` when the word stands beside it |

- In light the text is mixed with 12% ink, so that yellow is still easy to read. Every colour has 4.5:1 or more on `theme-ground` and on `code-bg`, inside included.
- Set `--t` for a text colour of its own. It is used as it is, without ink.
- `platforms/vscode/editor-badge.json` has the same numbers, for an editor that draws the badge itself. `npm run check` stops when the two differ.
