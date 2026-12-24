# ChoiceCards

Two to four ways to do something as cards, one of them chosen. Each has a name and a sentence, and an icon if it helps.

- **Use it for** a few choices that need a sentence, such as presets.
- **Not for** short names; use ButtonGroup. More than about four; use Choice.

They are radio buttons, so they work in a form and by keys without a script. With less room the cards stand below each other; `--card` is the least width of one, 160 px if you leave it out.

## In apps

`<vs:ChoiceCards SelectedIndex="0">` with `<vs:ChoiceCard Title="…" Text="…" Icon="…"/>` in it, or with an `ItemsSource` and `TitleBinding`, `TextBinding` and `IconBinding`. One is always chosen.
