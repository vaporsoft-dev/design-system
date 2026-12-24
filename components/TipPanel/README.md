# TipPanel

A few set amounts, a field for an own one, a message, and one button that names the amount. A wrong amount can't go out.

- **Use it for** a tip or a gift.
- **Not for** choosing a tier; use TierCard.

## Behaviour

With `js/vaporsoft.js` a set amount and an own one take each other's place. An own amount can have a point or a comma and two decimals, and must lie between `data-min` and `data-max`. While it doesn't, the field says so and the button is off.

The form sends `vs:tip` with `amount` and `message` in place of a submit. The payment is up to you: set `aria-busy="true"` on the form while it is on its way. `data-format` writes the amounts, `$0` if you leave it out, or `0 €`.

## In apps

`<vs:TipPanel Amounts="2 4 8 16" Amount="4" Min="1" Max="500" Sent="…"/>`. The event has the `Amount` and the `Message`.
