# PackageCard

What a package holds: its name, its size, and a part for each kind of file with its count. Below them there is room for a note.

- **Use it for** showing what goes out before an export or an upload.
- **Not for** files to choose from; use Table. A file to download; use DownloadRow.

## Behaviour

With `js/vaporsoft.js` a part gets the icon of its type: a name that ends in `/` is a folder. `data-lines` says how many lines of parts show at once. With more, two buttons in the head go through the pages, and how many there are follows the width. A card without `data-lines` shows all. `aria-busy="true"` on the size says that it is not known for sure yet.

## In apps

`<vs:PackageCard Title="cards.zip" Size="4.2 MB">` with `<vs:PackagePart Title="cards/" Detail="120"/>` in it, or with an `ItemsSource` and `TitleBinding` and `DetailBinding`. `Lines` is how many lines show at once, and `Footer` the note.
