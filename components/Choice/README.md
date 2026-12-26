# Choice

- **Use it for** turning one thing on (switch), several of a list (checkbox) or one of a few (radio).
- **Not for** more than about seven options; use Select.
- **Checkbox** for independent options, including the partly-checked state of a parent.
- **Radio** for one choice from a short list (two to five); use a select beyond that.
- **Switch** for settings that take effect at once. Never use a switch inside a form that has a Save button.

All three are 18 to 20 px, carmine when on, with the label to the right as a part of the target. On a page made for fingers give the row 44 px (see ControlSizes).

## Behaviour

`js/vaporsoft.js` runs the drawn ones (`role="checkbox"`, `radio`, `switch`); real inputs need no script.

- Space turns a checkbox or a switch. The arrows go through radios, which are one stop for Tab.
- The label is part of the target.
- `change` says that a person did it. `vsValue.get(el)` gives `true` or `false`, or the value of the radio group, and `vsValue.set(el, value)` sets it.
- **In a form** each is sent under its `data-name`, as an input is under its `name`: a checkbox or switch only when it is on, as its `data-value` or `on`. Radios share the `data-name` of their `role="radiogroup"`. Reset takes all back.
