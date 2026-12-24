# ColorPicker

For the Palette tools and Nfty. A square for strength and brightness, a strip for the hue, saved colours, and a hex field in mono with the current colour beside it. Always let people paste a hex.

- **Use it for** a free colour.
- **Not for** one of a few colours; show Swatch buttons.

## Behaviour

With `js/vaporsoft.js` the square, the strip and the field follow each other. The arrow keys move in the square, and with Shift ten times as far. Black and grey keep the hue. A hex that is wrong changes nothing, and the field shows the colour again when you leave it.

The element sends `vs:color` with `hex`. The button with `data-keep` adds the colour to the saved ones, or takes it out when it is there, and sends `vs:colors` with `colors`. Leave the button out for a fixed set. `vsColor.set(el, '#175cd3')` sets the colour.

## In apps

`<vs:ColorPicker Color="{Binding Paint}" Swatches="{Binding Saved}" CanKeep="True"/>`, in a panel or in the Flyout of a button.
