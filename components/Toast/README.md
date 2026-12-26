# Toast

A one-line confirmation in ink with paper text, centred near the bottom, for 2 seconds. Use it after copy, download or send. It is a `role="status"` region, so screen readers hear it.

- **Use it for** confirming in one line that something worked.
- **Not for** an error people must act on; use Notice.

## Behaviour

With `js/vaporsoft.js`:

```js
vsToast.show('Copied');
const t = vsToast.show('Uploading', { ms: 0 });      // stays until t.close()
vsToast.show('Saved', { kind: 'ok', look: 'sv-edge' }); // a glyph and a style
```

- It shows for 2 s. Up to four stand on each other, the newest at the bottom, and all wait while the pointer or the focus is on them.
- Screen readers read it out. An error is read out at once.
- For one with a button see Notice.

## Styles

Add one class to `.toast`.

| Class | Look | Use |
| --- | --- | --- |
| `.toast` | Paper text on ink | The default |
| `.sv-paper` | Ink text on panel in a hairline | Dark apps and over media |
| `.sv-edge` | A 3 px carmine edge | Brand confirmations such as Copied |
| `.sv-band` | Square band across the bottom of the window | Mobile and full-screen tools |

## Motion

Motion styles combine with any look. Under reduced motion they keep only the fade.

| Class | Look | Use |
| --- | --- | --- |
| default | Rises 8 px and fades | The default |
| `.sv-mo-fade` | Fades only | Busy screens |
| `.sv-mo-rise` | Rises 8 px and fades in, longer | Toasts at the bottom |
| `.sv-mo-drop` | Drops 6 px and fades in | Toasts at the top of the window |
| `.sv-mo-wipe` | Revealed from the start edge | Copy and download confirmations |
