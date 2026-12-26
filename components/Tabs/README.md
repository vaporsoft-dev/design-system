# Tabs

Underline tabs switch views inside a page: 40 px, a 2 px carmine line under the current one, counts as badges. Boxed tabs are a compact switch for code languages or panes. Vertical tabs lead settings. When tabs overflow they scroll sideways with a fade, never with a visible scrollbar.

- **Use it for** two to six views of the same thing.
- **Not for** steps in an order; use Stepper. One choice in a form; use ButtonGroup.

## Behaviour

With `js/vaporsoft.js`, on a `role="tablist"`:

- `aria-controls` on a tab names its page, a `<div class="tabp" role="tabpanel">`. The script shows the one of the selected tab and hides the others.
- The tabs are one stop for Tab. Left and Right go along them, Up and Down through vertical ones, Home and End to the ends.
- `change` on the `.tabs` says that a person went to another one.

## Styles

Add one class to `.tabs`. `.v` (vertical) and `.of` (overflow) combine with any look.

| Class | Look | Use |
| --- | --- | --- |
| `.tabs` | Underline: a 2 px carmine line under the current tab | Views inside a page, the default |
| `.bx` | Boxed segments; the current one fills ink | Code languages and small pane switches |
| `.sv-plate` | Open strip on a hairline; the current tab is an ink plate | Toolbars and dark headers where a line is too quiet |
| `.sv-mark` | Mono capitals with a square marker that fills carmine | Settings and dense panels |
| `.sv-crop` | The current tab sits in carmine crop marks on the tint | Specimen pages and brand surfaces |
| `.sv-fill` | The tabs share the full width, and the current one opens into the page | Open files under the title bar of a window |

A tab that can be closed ends in a small close glyph with the class `x`.

## Motion

Motion styles combine with any look. Under reduced motion they keep only the fade.

| Class | Look | Use |
| --- | --- | --- |
| default | The indicator moves at once | Fast tools, keyboard use |
| `.sv-mo-fade` | Colour, ground and line fade over 220 ms | Any look |
| `.sv-mo-grow` | The underline grows from the centre of the tab | Underline and vertical tabs |
| `.sv-mo-wipe` | The underline wipes in from the start edge | Underline and vertical tabs |
