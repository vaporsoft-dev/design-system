# Avatar

Avatars are square (2 px corners), like everything else in the clean room, and line up on one baseline with their caption under the left edge.

- **Use it for** a person, a group or an account.
- **Not for** a product; use ProductMark.
- **Initials** in Space Grotesk at 38% of the size, on one of six tints chosen from the name, so a person always gets the same colour: ink, carmine, cobalt, jade, violet, slate.
- **Loom mark**: for accounts without a photo, a mirrored 3 × 3 weave generated from the account id, with the carmine square on the centre column. No two look alike, and they read as Vaporsoft.
- **Presence**: a notch cut into the bottom right corner, flush with both edges (22% of the size, 6 px at least) and parted from the face by a 2 px ground gap: jade online, amber away, carmine busy, a hollow hairline square offline. It never hangs outside the tile, so it is never clipped.
- **Verified** takes the same notch in the top right corner, in jade with 検; **speaking** takes a 2 px carmine ring 2 px out; an **organisation** shows its kanji with the loom's carmine square.
- **Groups** sit side by side 2 px apart, never overlapping, so no initials are cut; the last tile counts the rest.
- **People rows**: 40 px avatar, name and handle, and a role badge on the right.
- Sizes: 20, 24, 32, 40, 56, 72.

## Styles

Add one class to `.av5`. Sizes, presence, verified and groups work with every style.

| Class | Look | Use |
| --- | --- | --- |
| `.av5` | Square tile in a tint chosen from the name | People, the default |
| `.sv-outline` | Ink initials on panel inside a hairline; ignores the tint | Quiet lists and dense tables |
| `.sv-mono` | Mono initials | Technical surfaces: commits, logs, the terminal |
| `.sv-corner` | The loom's carmine square in the top left corner | Team and staff accounts |
