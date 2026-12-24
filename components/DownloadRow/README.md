# DownloadRow

Lists release files. The file-type badge leads, then the file name and a mono line with size, platform and checksum; the download button sits on the right.

- **Use it for** the files of a release, one per system.
- **Not for** a single download; use Button.

## Styles

Add one class to each `.dlr`.

| Class | Look | Use |
| --- | --- | --- |
| `.dlr` | Framed row | The default |
| `.sv-dense` | 32 px file badge, tighter row | Long file lists |
| `.sv-bare` | No frame, hairline under each row | Inside a release card |
| `.sv-edge` | Carmine edge | The recommended download |
| `.sv-cell` | The file badge in its own well cell | Download pages |
