# CopyButton

Copies a value and says so. The label changes to **Copied** with a check for 1.5 s, then returns. If the clipboard is blocked it says **Select to copy** in vermilion and selects the text instead. Always set an `aria-live="polite"` region so screen readers hear the result.

- **Use it for** copying a value or a code block with one click.
- **Not for** any other action; use Button.

Use the borderless `.cw-btn` inside code windows and commands, and the bordered `.copy` on its own.

## Styles

The behaviour is the same for every style; only how **Copied** lands changes. They work on `.copy` and `.cw-btn`.

| Class | Look | When to use |
| --- | --- | --- |
| `.copy` | the glyph and label swap to the check and Copied | the default |
| `.copy.sv-flash` | an ok tint washes out of the button (danger for a failure) | where the button is small and easy to miss |
| `.copy.sv-stamp` | a small 済 seal stamps in after the label | hashes, keys and release ids |
| `.copy.sv-tick` | the copy glyph gives way to a check that draws itself | commands and code windows |
