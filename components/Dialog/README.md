# Dialog

Centred over a 48% ink scrim (64% in dark). The title says the decision; the body says what happens; the foot on the well has the actions, primary or danger on the right. Destructive dialogs name the thing and say it cannot be undone.

- **Use it for** a decision that stops everything else.
- **Not for** a message; use Toast. A long form; use a page or Drawer.

## Sizes

| Class | Width | For |
| --- | --- | --- |
| none | 420 | a question |
| `md` | 520 | a few fields |
| `lg` | 640 | a form |
| `wide` | 800 | a form in two columns, or a table |

A dialog never gets larger than the page: the body scrolls, and the title and the buttons stay. Add `dz` and a `warning` glyph before the title for something that can’t be undone. A `.dlg-n` at the start of the foot holds a hint, such as the keys.

## Behaviour

Leave `open` off the element. With `js/vaporsoft.js` a button with `aria-haspopup="dialog"` opens the one its `aria-controls` names, or the one right after it. From code:

```js
vsDialog.open(document.getElementById('rename')).then(function (answer) {
  if (answer === 'save') { … }        // '' when the person leaves
});
```

- A button with a `value` closes the dialog with that answer; `data-close`, Esc and the close button leave it without one. `vsDialog.close(dialog, 'save')` does it from code.
- With `{ outside: true }` a click beside it leaves too.
- To keep it open, such as while it saves, call `preventDefault()` on its `cancel` event.
- A form starts in its first field, a question on its safest button. The focus stays inside and goes back to where it was.
- A dialog can open another one. Only the top one dims.

## In apps

```csharp
if (await Dialog.ConfirmAsync(this, "Delete 3 exports?", "You can’t undo this.", "Delete 3 files", danger: true)) …

var name = await Dialog.ShowAsync<string>(this, new Dialog { Title = "Rename recipe", Content = field, Actions = { cancel, rename } });
```

The page below can’t be used, and the title bar still moves and closes the window. Shortcuts that the app puts on the window itself keep working, so check `IsOpen` in those that must not.
