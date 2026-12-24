# SettingsRow

One setting: its title and a sentence of help on the left, its control on the right.

- **Use it for** every setting of an app, inside a section of an AppPage.
- **Not for** a form with a save button; use FormSection.

| Class | What it is |
| --- | --- |
| `set` | The row. On a narrow page the control moves below the words. |

The first `div` holds the words: `b` for the title and `small` for the help. After it comes one control: a switch, a Select, a ButtonGroup, a TextField or a small button. Give the control the title as its `aria-label`.
