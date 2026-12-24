# ViewFrame

A frame around a 3D view. A drag turns the model, the wheel zooms at the pointer, and buttons show its sides. It holds the angles; what draws the model is yours.

- **Use it for** one model that people look at from all sides.
- **Not for** flat pictures; use PixelCanvas.

Put what draws in `.vwf-v`: a canvas, or a few elements in CSS 3D as here. Leave out `.vwf-b` for the view without its buttons.

## Behaviour

With `js/vaporsoft.js`:

- A drag turns, a drag with the right button or with Shift moves. The arrow keys do the same.
- The wheel, `+` and `-` zoom. A double click or Home goes back to the view it started with, which `data-yaw` and `data-pitch` give.
- The turntable turns by itself, `data-speed` degrees in a second (30). It stands still while it is hidden or held, and stays off where less motion is wanted.

The view sends `vs:camera` with `yaw` (0 to 360), `pitch` (-89 to 89), `zoom`, and `x` and `y`, how far the model is moved in heights of the view. The same values are in the custom properties `--yaw`, `--pitch`, `--zoom`, `--x` and `--y`. `vsView.set(el, { yaw: 90 })` changes them and `vsView.get(el)` reads them.

## In apps

`<vs:ViewFrame Yaw="{Binding Yaw}" Pitch="{Binding Pitch}">` around the control that draws, which draws again on `ViewChanged`. `IsTurning` is the turntable, `TurnSpeed` its speed. It follows the Windows setting for animation; elsewhere set `Motion.IsReduced`.
