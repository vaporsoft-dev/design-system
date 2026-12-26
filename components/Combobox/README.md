# Combobox

For one or more out of a list too long to read. The field keeps the focus while the list below it narrows, and the letters that match are carmine.

- **Use it for** a project, a person, a country: a long list where people know the name.
- **Not for** up to about ten options; use Select. A search with free text; use SearchField.

## Behaviour

`js/vaporsoft.js` runs a `.cb7` with a text field and a `role="listbox"` after it.

- Typing narrows the list to the options with every word, in any order. The arrows move, Enter picks, Esc closes, then empties.
- Text that is no option goes back to the picked one when the focus leaves. An empty field is no value.
- **Several:** put `aria-multiselectable="true"` on the list and the class `tags` on the `.iw`. Each pick is a chip, and Backspace in the empty field takes the last one away.
- `data-value` on an option is its value, else its first line. `vsValue.get(el)` and `vsValue.set(el, value)` read and set it, `change` says that a person did, and in a form it goes out under the `data-name` of the `.cb7`.

For a list that comes from a server, fill it yourself:

```js
combo.addEventListener('vs:query', async (e) => {
  e.preventDefault();
  list.innerHTML = rows(await find(e.detail.text));   // <div class="cb7-i" role="option"><b>Akira</b></div>
});
```
