# ThemePalette

The colours for a theme of another program: a code editor, a terminal, a notes app. Two ramps lie underneath, and three groups of names stand on them. A name says what the colour is for and never which program it is for, so one set serves them all.

- **`code-`** colours words in code, wherever code is shown. The CodeWindow, the DataInspector and the code of the apps use the same names.
- **`term-`** is the sixteen colours that every terminal asks for.
- **`theme-`** is the few surfaces where a theme differs from a page: it lies on paper or on ink, not on white. For everything else use the names there are, such as `ink`, `soft`, `carmine`, `ok` and `carmine-tint`.

How to make a theme:

- Take each colour from a name, never from a hex value or a step of a ramp. In `tokens/tokens.json`, `ref` says which colour a name points to and `value` what that is. `npm run generate` stops when the two differ, or when a word is under 4.5:1 on `theme-ground` or `code-bg`.
- An editor needs all three groups, a terminal only `term-` with `theme-ground` and `ink`, a notes app `code-` and `theme-`.
- A selection, a hover or the current line is a wash: `carmine` or `ink` at a low opacity over the ground.
- `warn` is the only yellow. It is for warnings and small marks, never for code.
- A high contrast theme may push a colour further than its name says, towards `ink`. Everything else stays with the names.

## Ramps

The steps of both ramps have the same numbers, and a step of ink is about as light as the same step of carmine. The ink ramp ends at `brand-graphite`. 250 and 350 are there for code: the first reads on ink, the second on paper.

## Code

| Name | For | Light | Dark |
| --- | --- | --- | --- |
| `code-ink` | Plain code and variables. | `ink` | `ink` |
| `code-keyword` | Keywords, tags, commands and main headings. | `carmine` | `carmine` |
| `code-string` | Strings. | `ink-400` | `ink-100` |
| `code-type` | Types, classes and the keys of data. | `carmine-600` | `carmine-50` |
| `code-number` | Numbers, true, false and null. | `ink-600` | `ink-50` |
| `code-comment` | Comments and prompts. | `ink-350` | `ink-200` |
| `code-func` | Calls and decorators. | `carmine-500` | `carmine-100` |
| `code-modifier` | Imports, and words such as public, static and this. | `carmine-350` | `carmine-250` |
| `code-builtin` | Built-in types and namespaces. | `carmine-500` | `carmine-200` |
| `code-attribute` | Attributes and CSS properties. | `carmine-500` | `carmine-100` |
| `code-operator` | Operators. | `carmine-350` | `carmine-200` |
| `code-escape` | Escapes and placeholders inside a string. | `carmine` | #ef6b7d |
| `code-member` | Properties and fields. | `ink-700` | `ink` |
| `code-param` | Parameters. | `ink-500` | `ink-50` |
| `code-punct` | Brackets, commas and quotes. | `ink-350` | `ink-200` |

## Terminal

| Name | For | Light | Dark |
| --- | --- | --- | --- |
| `term-black` | 0, black. | `ink` | `line-strong` |
| `term-red` | 1, red. | `carmine` | `carmine` |
| `term-green` | 2, green. | `ok` | `ok` |
| `term-yellow` | 3, yellow. | `warn` | `warn` |
| `term-blue` | 4, blue. | `info` | `info` |
| `term-magenta` | 5, magenta. | #6941c6 | #b692f6 |
| `term-cyan` | 6, cyan. | #0e7490 | #3cc8d6 |
| `term-white` | 7, white. | `soft` | `soft` |
| `term-bright-black` | 8, bright black. | `ink-350` | `ink-200` |
| `term-bright-red` | 9, bright red. | `danger` | #ef6b7d |
| `term-bright-green` | 10, bright green. | `ok` | #5fd99b |
| `term-bright-yellow` | 11, bright yellow. | `warn` | `warn` |
| `term-bright-blue` | 12, bright blue. | `info` | #84c4ff |
| `term-bright-magenta` | 13, bright magenta. | #6941c6 | #b692f6 |
| `term-bright-cyan` | 14, bright cyan. | #0e7490 | #3cc8d6 |
| `term-bright-white` | 15, bright white. | `ink` | `ink` |

## Window

| Name | For | Light | Dark |
| --- | --- | --- | --- |
| `theme-ground` | Ground of the editor or terminal. | `brand-paper` | `brand-ink` |
| `theme-side` | Ground of the side bar and the tabs. | `brand-paper` | `alt` |
| `theme-frame` | Ground of the window frame. | `blush` | `panel` |
| `theme-raised` | Ground of menus and popups. | `well` | `brand-graphite` |
| `theme-well` | Ground of input boxes. | `well` | `well` |
| `theme-line` | Hairlines between and inside areas. | `carmine-50` | `line` |
| `theme-mute` | Dim text and line numbers. | `ink-350` | `mute` |
