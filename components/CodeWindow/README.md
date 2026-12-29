# CodeWindow

A window for code: title bar with three squares, file name, language tag and Copy; optional tabs; numbered lines; an optional footer. See **Code windows** for the syntax palette and ThemePalette for all names of code colours.

- **Use it for** a block of code with a file name.
- **Not for** one command; use Command.

Mark lines as `<span class="l">`; highlight one with `.l.hl`. Token spans: `.k` keyword, `.s` string, `.t` type, `.f` function, `.n` number, `.c` comment, `.p` prompt, `.o` output. Add `.nolines` to drop the gutter (terminals). Copy must skip `.p` and `.o` spans and the gutter.
