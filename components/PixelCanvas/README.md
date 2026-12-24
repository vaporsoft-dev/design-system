# PixelCanvas

A small picture, pixel by pixel. It fits its frame, zooms up to 16 times at the pointer, pans, and shows a grid once the pixels are 6 px wide. A checkerboard shows through where the picture is transparent; one square is one pixel.

- **Use it for** drawing on or looking closely at a small picture.
- **Not for** a photo that only has to be seen; use MediaCard.

## Attributes

| Attribute | What it does |
| --- | --- |
| `data-grid` | shows the lines between the pixels |
| `data-backdrop` | `light`, `dark` or `none` instead of the checkerboard |
| `data-pan` | the buttons that pan: `middle`, or `any` for a picture to look at. The others draw. Without it the middle and the right one pan |
| `data-max` | the most it zooms, 16 without it |

Put an `<img>` or a `<canvas>` in `.pxc-p`. More of them after it lie on top as layers, each as large as the picture.

## Behaviour

With `js/vaporsoft.js` the wheel zooms, `+`, `-` and `0` zoom, the arrow keys pan, and Esc cancels a stroke. The element sends:

- `vs:stroke` with `phase` (`start`, `move`, `end` or `cancel`), `x`, `y` and `button`. A stroke starts on the picture and stays in it. A fast one skips pixels, so draw a line from the last one.
- `vs:hover` with `x` and `y`, or `null` beside the picture
- `vs:view` with `zoom`, `scale`, `left` and `top`, to place something of your own over it

`vsPixels.set(el, { zoom: 2 })`, `vsPixels.fit(el)` and `vsPixels.view(el)` do the same from code. Call `vsPixels.refresh(el)` after a layer got another size.

## In apps

`<vs:PixelCanvas Source="{Binding Picture}" ShowGrid="True" StrokeStarted="OnDraw" StrokeMoved="OnDraw"/>`. Draw into the bitmap and call `Refresh()`. A control in `Overlay` can bind to `Frame` to know where the pixels are.
