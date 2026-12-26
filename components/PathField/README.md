# PathField

A path in mono with the button that finds it. The field takes typing and pasting too.

- **Use it for** the folder or file a setting points at.
- **Not for** uploading; use FileDrop.

## Behaviour

A page can't open folders by itself, so Browse sends `vs:browse` with the path and a `set` for the new one. Open the FilePicker with the folders your app knows, or the dialog of the computer in a desktop shell:

```js
field.addEventListener('vs:browse', async (e) => {
  const path = await chooseFolder(e.detail.path);   // your dialog
  if (path) e.detail.set(path);                     // fills the field and sends change
});
```

A path longer than the field shows in full under the pointer.
