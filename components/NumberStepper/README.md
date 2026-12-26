# NumberStepper

For small whole numbers: seats, copies, retries. The value is mono and centred, with the unit in mute. Hold a button to repeat. Disable the minus at the minimum rather than hiding it.

- **Use it for** a small number that is changed by one or two.
- **Not for** a value in a wide range; use Slider or TextField.

## Behaviour

With `js/vaporsoft.js`, on the `.num`:

| Attribute | What it does |
| --- | --- |
| `data-min` | The smallest number, 0 when it isn't there. |
| `data-max` | The largest number. |
| `data-step` | How much one press changes, 1 when it isn't there. |
| `data-name` | The name it is sent under in a form. |

At a limit the button that would pass it is disabled. The up and down arrows step it too. `change` says that a person did it, and `vsValue.get(el)` and `vsValue.set(el, 4)` read and set it.
