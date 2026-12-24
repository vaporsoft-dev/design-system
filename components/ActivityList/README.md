# ActivityList

A feed of commits, merges, releases, issues and stars, newest first and grouped under day captions.

- **Use it for** what happened, by day.
- **Not for** versions of a product; use Timeline.
- Each row: a 28 px type tile (commit, merge, issue, star; releases take the 版 seal), the subject in sentence case with its **conventional commit type as a separate mono tag** (`feat` jade, `fix` carmine, `ci` slate, `docs` cobalt), then a meta line: 16 px avatar, author, time, and the hash or number in a mono chip.
- Lines changed sit on the right in mono: added in jade, removed in carmine.
- A hairline spine joins the tiles, so the eye runs down the left edge.
- **Compact** form for sidebars: a 6 px square in the event's colour, one line, the age right-aligned.

Write subjects as sentences people can read ("Keep the window position when DPI changes"), not raw commit prefixes.

## Styles

Add one class to `.ac5`. The compact list `.ac5c` is its own form.

| Class | Look | Use |
| --- | --- | --- |
| `.ac5` | Type tiles on a hairline spine | Product and profile pages, the default |
| `.sv-cards` | Each event in a closed frame; releases take a carmine edge | A short feed on a band |
| `.sv-dense` | 20 px tiles and tighter rows | Sidebars and panels |
| `.sv-ledger` | No spine or tile frames; hairlines between events | Long histories and audit logs |
