# Layout and snap sections

## The page is a stack of screens

Every page is a column of `section.sec` blocks, each at least one viewport tall (`100dvh`), that snap as the reader scrolls. The document scroller sets `scroll-snap-type: y mandatory` on screens at least 820px wide and 640px tall, and `proximity` everywhere else so long content never traps a phone.

Each section has:

- an **id row** pinned under the header: `01 / 06 · Studio` on the left in mono with the number in carmine, a document id on the right (`VS-001 · REV 26.12`). On phones it becomes static and drops the right side.
- a **section head**: the kanji in carmine (`font-kanji`, 40 to 60px), a mono label above the title, the title in `font-heading`, an optional one-line lead.
- one block of content, vertically centred.

Grounds alternate `bg`, `alt`, `bg`. The last section holds the footer at its foot and drops snapping on its bottom edge.

## The pager

A fixed column of hairline ticks on the right edge, one per section. The current one grows to 28px and turns carmine; hovering shows `02 · Products`. Hidden under 820px.

## Header

64px, fixed, `bg` at 88% with a blur, one `line` hairline below. Lockup left; nav links (12px, uppercase, tracked 0.1em) right; the current section's link gets a carmine underline; one primary `sm` button; a theme toggle; a menu button under 900px.

## Grid

Content width 1240px with `clamp(16px, 4vw, 48px)` gutters. Cards sit in a 3, 2, 1 column grid (breaks at 1000px and 620px). Two-column splits collapse at 900px.

## Long reading

Documentation and manuals opt out of snapping: give their container `scroll-snap-type: none` and use a sticky table of contents. Snap is for presenting; reading flows.
