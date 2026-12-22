# Code windows

Code and commands get their own object: a window with a title bar, not a grey box. It reads as a clean-room instrument panel.

## Parts

1. **Title bar** (`code-bar` ground, 38px): three 7px squares (the first carmine), the file or shell name in mono `soft`, a language tag, and a **Copy** button.
2. **Tabs** (optional): for alternatives of the same thing (.NET CLI, PackageReference, Program.cs). The active tab gets a 2px carmine underline and the code ground. Arrow keys move between tabs.
3. **Body**: 13px mono on 1.7, line numbers in a gutter that copy ignores. One line may be highlighted (`.l.hl`: `carmine-tint` wash and a 2px carmine edge) to show the line that does the work.
4. **Footer** (optional): uppercase mono facts split by dots, with an `ok` tick for a passing state, and one right-aligned note.

A one-line **Command** is the compact form: a `$` prompt in carmine, the command, and a Copy button flush right. Use it for install lines.

## Syntax palette

| Token | Light | Dark | Marks |
| --- | --- | --- | --- |
| `code-keyword` | #a11f31 | #ef6b7d | keywords, JSON keys, commands |
| `code-string` | #2f6b46 | #8fd4a6 | strings |
| `code-type` | #5b3fa0 | #b9a3f0 | types, classes, tags |
| `code-func` | #1f5c8a | #7db8e6 | functions, attributes |
| `code-number` | #8a5a12 | #e0b062 | numbers, versions |
| `code-comment` | #736d63 | #8a867e | comments, terminal output |

Highlighting is hand-marked with spans (`.k .s .t .f .n .c`) or produced by any highlighter that maps to these six roles (Shiki and Prism themes are a direct mapping).

## Copy behaviour

Copy takes the visible tab's lines without line numbers, prompts (`.p`) or output lines (`.o`). The button reads **Copied** for 1.5 seconds, or **Select to copy** when the clipboard is blocked.
