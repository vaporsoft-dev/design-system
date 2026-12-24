# FlowDiagram

How a product family fits together, drawn like a wiring schematic. Nodes are flat rectangles with a mono id (`P` provider, `F` fabric, `S` surface), a heading and one line. The fabric node takes the carmine tint and border, and a product node may carry its kanji tile.

- **Use it for** how the parts of a system fit together.
- **Not for** the steps of a person; use Stepper.
- Wires are 1 px, orthogonal, and end in a small solid arrow. Data leaving the fabric is carmine; data coming in is ink.
- Planned parts and their wires are dashed and muted.
- Junctions are 6 px open squares. Wire labels are 9 px mono capitals sitting on the wire.
- The header names the flow (`PF-01`) and carries the legend; the footer counts what is shipped and planned.

Draw it as SVG on the 16 px dot field so it scales and prints. Under 640 px, stack the three columns top to bottom.
