# FileDrop

A dashed well that takes files by drop or by click. While files are over it, the border turns carmine with the tint and the line says what a release does. Each file then gets a row (`.upr`, in a `.upl` after the well): its type badge, name, size and progress; on finish the line says **Done** in green, or the reason it failed in vermilion with a Retry button.

- **Use it for** uploading files.
- **Not for** choosing one file in a form with other fields; use a file input in a TextField. Files the app already knows; use FilePicker.

## Behaviour

`js/vaporsoft.js` runs it. The rules are on the elements:

| Where | What it does |
| --- | --- |
| `accept` on the input | The types it takes, as in HTML: `.png,.svg` or `image/*`. Another file gets a row that says so. |
| `multiple` on the input | Takes more than one file. Without it a new file replaces the last one. |
| `data-max` on the `.drop` | The largest file, in MB. |
| `aria-disabled="true"` on the `.drop` | Takes nothing. |

The accepted files are in the input, so a form sends them with its other fields and needs no script. To send each file at once, listen to `vs:files` on the `.drop`. It comes for new files and again when someone presses Retry:

```js
drop.addEventListener('vs:files', (e) => e.detail.files.forEach(async (f) => {
  try {
    await upload(f.file, { signal: f.signal, onProgress: f.progress }); // your request; progress takes 0 to 1
    f.done();
  } catch (err) { f.fail(err.message); }
}));
```

`f.signal` is aborted by Cancel and Remove. `f.done('Imported')` replaces the word Done.

A file dropped beside the well does not replace the page.

## Avalonia, WPF and WinUI 3

The same well is a control, `vs:FileDrop`. A click on it opens the FilePicker.

```xml
<vs:FileDrop Accept="Images: .png .svg; Archives: .zip" MaxSize="50" Hint="PNG, SVG or ZIP, up to 50 MB" Added="OnAdded"/>
```

```csharp
async void OnAdded(object? sender, FilesAddedEventArgs e)
{
    foreach (var file in e.Files)
        try { await Upload(file.Path, share => file.Progress = share, file.Cancelled); file.Done(); }
        catch (HttpRequestException) { file.Fail("The server did not answer"); }
}
```
