# SizeField

A width and a height in whole pixels. While they are linked, typing one changes the other so that the ratio stays. Neither gets smaller than 1 or larger than its `max`.

- **Use it for** the size of a picture or a canvas.
- **Not for** one number; use NumberStepper.

## Behaviour

`js/vaporsoft.js` keeps the ratio from before the typing, so rounding never adds up. Half pixels round to the nearest even pixel (4.5 becomes 4; 5.5 becomes 6), matching the desktop controls. Leaving an empty field restores its last accepted value. Width and height each use their own HTML `max`. When the other side would get longer than its `max`, both stop at the largest size with that ratio. The fields send `input` as always, and the element sends `vs:size` with `width` and `height`. After you set a field from code, call `vsSize.refresh(el)`.

## In apps

`<vs:SizeField PixelWidth="{Binding Width}" PixelHeight="{Binding Height}"/>`. A size that the app sets is never changed by the link.
