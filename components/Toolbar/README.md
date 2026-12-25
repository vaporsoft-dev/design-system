# Toolbar

A bar of 32 px icon buttons in groups split by hairlines. Toggles show their on state with the carmine tint. A search field or the primary action may sit at the end. When space runs out, whole groups move to the next line.

- **Use it for** the tools for the content below it.
- **Not for** actions of a whole page; use Button.

## Groups

Each `.tg` stays on one line. Give it `role="group"` and a name; toggle buttons in one group are one choice, as everywhere.

| Class | What it does |
| --- | --- |
| `grow` | takes the space that is left; its last tool gets wider |
| `end` | stands at the far end of its line |

With `js/vaporsoft.js`, Left, Right, Home and End go from button to button.

A bar of one line can also do without groups: put a `.sep` between tools and a `.grow` before the end.

## Styles

| Class | Look | Use |
| --- | --- | --- |
| `.tbar` | Across the top of what it works on | The default |
| `.sv-float` | As wide as its tools, with an ink border, on one line | A picture or an editor with nothing round it; place it at the foot |

## In apps

```xml
<vs:Toolbar AutomationProperties.Name="Drawing">
  <vs:ToolGroup>…</vs:ToolGroup>
  <vs:ToolGroup Stretch="True" MaxWidth="320">…</vs:ToolGroup>
  <vs:ToolGroup AtEnd="True">…</vs:ToolGroup>
</vs:Toolbar>
```

There the bar also picks the line breaks that leave the least space empty.
