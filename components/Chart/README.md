# Chart

Charts are quiet: hairline axes, mono tick labels, no gridlines inside the plot unless values must be read. Series take `--chart-1` to `--chart-6` in order; carmine is always the series that matters most. Highlight one bar in carmine and leave the rest slate. Label lines at their end instead of a legend when there are three or fewer.

- **Use it for** a small line, bar or share inside a card or a row.
- **Not for** a chart people study; use ChartKit.

## Styles

Add one class to `.chart`. Series colours never change with the style.

| Class | Look | Use |
| --- | --- | --- |
| `.chart` | Hairline frame on panel | The default |
| `.sv-plate` | The title on a band across the top | Dashboards with many charts |
| `.sv-grid` | A faint dot grid under the plot | When values must be read off |
| `.sv-bare` | No frame or padding | Inside cards and panels |
| `.sv-crop` | Crop marks in place of the frame | Reports and brand pages |
