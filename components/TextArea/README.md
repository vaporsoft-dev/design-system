# TextArea

Same well and states as the text field, at least 96 px tall, growing with its content up to 320 px before it scrolls. Show a count when there is a limit, and turn it vermilion past the limit.

- **Use it for** text of more than one line.
- **Not for** a name or a number; use TextField or NumberStepper.

## Behaviour

With `js/vaporsoft.js` it grows and shrinks with its text. A height that a person drags stays. For the count, put `<span class="cnt-r" data-limit="280"></span>` in the `.fld`: it shows **14 / 280**, and past the limit it turns vermilion and the field is marked invalid. It doesn't stop the typing, so people can shorten what they pasted.
