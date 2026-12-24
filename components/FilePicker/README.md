# FilePicker

A dialog over folders and files: places at the side, the way to the open folder, search, a list that sorts by name, date and size, and a foot with the name, the file type and the two buttons. One frame for three jobs: open files, save under a name, choose a folder. It says why a list is empty, and asks before it replaces a file.

- **Use it for** files the app itself knows: a media library, a project, a server, or the disk in a desktop app.
- **Not for** files on a visitor's own computer, which a web page can't list; use FileDrop, or a file input.

## Behaviour

`js/vaporsoft.js` runs it. Put the dialog in the page without `open`, and say what is in a folder:

```js
const files = await vsFiles.open(document.querySelector('.fpk'), {
  read: (path, signal) => fetch('/files?in=' + encodeURIComponent(path), { signal }).then((r) => r.json()),
  path: '/Pictures',
  accept: 'Images: .png .jpg; Documents: .pdf',
  multiple: true,
});
```

It gives a list of `{ name, path }` with everything `read` gave for the file, or an empty list when the person cancels.

| Option | What it does |
| --- | --- |
| `read(path, signal)` | Gives `[{ name, folder, size, modified }]`, or a promise of it. `folder: true` marks a folder, `size` is in bytes. An error shows its message with Try again. |
| `path` | The folder it starts in. `/` when it is not set. |
| `mode` | `open`, `save` or `folder`. |
| `accept` | The types, each list with its name, parted by semicolons. When saving, the first type is added to a name without one. |
| `multiple` | Opens more than one file. |
| `name` | The name to save as. |
| `places` | `[{ name, path }]` for the side. Without it the ones in the markup stay. |
| `root`, `title` | What the top folder and the dialog are called. |

Keys: the arrows, Home and End move, Shift and Ctrl select more, Enter opens, Backspace goes back, Alt and the up arrow go up, and a letter goes to the next name that starts with it.

## Avalonia, WPF and WinUI 3

There it shows the disk of the computer. `Accept` is written the same way.

```csharp
var paths = await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg; Documents: .pdf", Multiple = true });
var target = await FilePicker.ShowAsync(this, new() { Mode = FilePickerMode.Save, FileName = "report.pdf", Accept = "PDF: .pdf" });
```

Both give the whole paths, and none when the person cancels. The control `vs:FilePicker` is the same picker inside a page, with the events `Accepted` and `Cancelled`.
