# Notice

Toasts confirm what just happened in one line, bottom centre, for 4 s (errors stay until dismissed). They may carry one action such as Undo. For page-wide news use the Banner.

- **Use it for** a result that needs an action, such as undo or retry.
- **Not for** a simple confirmation; use Toast.

## Behaviour

With `js/vaporsoft.js`:

```js
vsToast.show('3 files deleted', { action: 'Undo', run: restore });
vsToast.show('Export failed', { kind: 'error', action: 'Retry', run: exportAgain });
```

`kind` is `ok` or `error`. One with an action shows for 4 s, an error until someone closes it. `ms` sets another time, `0` for none.

## Styles

Notices are toasts: add one class to `.toast`. The motion styles are listed on Toast.

| Class | Look | Use |
| --- | --- | --- |
| `.toast` | Paper text on ink | The default |
| `.sv-paper` | Ink text on panel in a hairline | Dark apps and over media |
| `.sv-edge` | A 3 px edge in the state colour | When success and failure must be told apart at a glance |
| `.sv-band` | Square band across the bottom of the window | Mobile and full-screen tools |
