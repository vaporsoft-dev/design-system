# ShortcutRecorder

A button in the shape of a field. A press on it listens, and the next keys are the shortcut.

- **Use it for** the shortcuts people can change in the settings of an app.
- **Not for** showing a shortcut; use Kbd.

## Behaviour

- It takes a key with Ctrl, Alt or ⌘, or a function key. A letter alone would stop people from typing it.
- While it listens nothing else on the page hears the keys. Esc keeps the old shortcut, Backspace or Delete takes it away, Tab leaves.
- `data-value` holds the shortcut as `Ctrl+Shift+K`, empty for none. `change` says that there is a new one.
- `aria-label` names what the shortcut does; the script adds the keys to it.
- The browser keeps a few for itself, such as Ctrl W and Ctrl T. They never arrive.

Check in `change` whether another command has the shortcut, and say which one beside the field.
