# Accordion

For FAQs and long settings. Each row is a 48 px button with an optional kanji, the title and a chevron that turns when open. Content indents to the title. Space or Enter toggles.

- **Use it for** sections of which people need one or two.
- **Not for** content everyone has to read.

## Styles

Add one class to `.acc`.

| Class | Look | Use |
| --- | --- | --- |
| `.acc` | Hairline rows, chevron turns when open | FAQs and long settings, the default |
| `.sv-boxed` | Each section a closed frame 8 px apart; the open one takes a carmine edge | Few long sections, on a band |
| `.sv-band` | One frame; titles on the band ground, the open one on panel with a carmine top rule | Settings groups in a panel |
| `.sv-index` | Mono numbers 01, 02 before each title, 40 px rows | Ordered steps and numbered questions |

## Motion

Motion styles combine with any look. Under reduced motion they keep only the fade.

| Class | Look | Use |
| --- | --- | --- |
| default | Content appears at once | Dense settings |
| `.sv-mo-fade` | Content fades in | Any look |
| `.sv-mo-drop` | Content fades in from 6 px above | FAQs |
| `.sv-mo-unfold` | Content is revealed from the top down | Long answers |
