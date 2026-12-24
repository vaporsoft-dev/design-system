# ChartKit

Charts share one hand: hairline grids, mono 9 px labels, square markers, flat fills, no rounded bars, no gradients except the single 16% area wash under the lead series. Carmine is the series that matters; cobalt the comparison; slate the rest. Jade and amber appear only when the data is good or bad news.

- **Use it for** a chart with axes, a legend and labels.
- **Not for** one number; use StatBlock.

| Kind | Use it for | Rule |
| --- | --- | --- |
| Line + area | one trend against another | lead series in carmine with a wash; forecast dashed after a hairline marked FORECAST |
| Stacked bars | parts of a total over time | 1 px gaps between stack layers, no outlines |
| Ranked bars | top-n comparison | sort descending, value at the bar end, the winner in carmine |
| Heatmap | activity by day | 9 px squares on an 11 px pitch, five steps from well to carmine |
| Histogram | a distribution | bars touch; the tail past the percentile line turns carmine |
| Scatter | two measures | 5 px square points; points past the limit turn carmine; trend line dashed |
| Step | versions and states over time | right-angle steps, open square markers at releases |
| Bullet | actual against target | three grey bands, a 6 px carmine bar, a 2 px ink target tick |
| Waterfall | how a total was built | gains jade, losses carmine, totals cobalt or slate, hairline connectors |
| Slope | rank change between two dates | one line per item, the mover in carmine |
| Uptime strip | status over days | 4 px bars: ink-grey up, amber degraded, carmine down |
| Segment meter | live load | 20 squares per row, value in mono on the right |
| KPI table | several numbers at once | name, value, 96 px sparkline, delta coloured by whether the change is good |

Every chart sits in a figure with a mono caption and a hairline frame, and names its unit. Never use more than three series colours in one chart.
