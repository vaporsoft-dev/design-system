# Badge

Badges label a thing with a state. Each of the six meanings has a colour **and** a kanji, so it still reads in grey, in print and for people who do not see the colour.

- **Use it for** a fixed meaning: new, beta, stable, deprecated.
- **Not for** a live state; use StatusIndicator.

| Meaning | Class | Kanji | Use |
| --- | --- | --- | --- |
| Stable | `ok` | 安 steady | passing, healthy, online |
| Beta | `warn` | 試 trial | beta, slow, deprecated |
| Failing | `dg` | 誤 error | failing, removed, down |
| Preview | `info` | 予 ahead | preview, early access |
| Release | `car` | 版 edition | releases and the brand |
| Draft | plain | 稿 draft | drafts and plain facts |

Forms, all 20 px tall with mono capitals and 2 px corners:

- **Soft** (tint ground): the default in lists and tables. **Solid**: the one thing that must be seen. **Outline**: quiet labels beside headings.
- **Kanji plate**: the meaning's kanji in a 20 px square of its colour, then the word. For headers and release pages.
- **Edge**: a 2 px bar in the state colour on a well, like a spec plate. For tables with many rows.
- **Notched**: the top right corner cut off like the file glyph's fold. For new and featured.
- **Serial**: a plate id inside crop marks (`VS-AK-01`), for builds and assets.

Plus a 6 px square **dot** for live states, **counts** (99+ caps), **versions** split into channel and number, and **removable** badges in filters.

## Styles

Each form is one class on `.bdg` (or its own class); the meaning class is a second. These are the badge styles.

| Class | Look | Use |
| --- | --- | --- |
| `.bdg.sft` | Soft: tint ground | Lists and tables, the default |
| `.bdg.sol` | Solid fill | The one thing that must be seen |
| `.bdg.out` | Outline | Quiet labels beside headings |
| `.b7-kp` | Kanji plate | Headers and release pages |
| `.b7-ed` | Edge: a 2 px state bar on the well | Tables with many rows |
| `.b7-nt` / `.b7-sr` | Notched corner / serial plate in crop marks | New and featured / builds and assets |
