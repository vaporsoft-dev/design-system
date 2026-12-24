# Inspector

A property rail that follows the width its host provides (up to 300 px on the web). Each row is a mono label and a compact 28 px control: text, number with unit, colour, select or switch. Changes apply at once; mixed values show "Mixed".

- **Use it for** the properties of the selected thing.
- **Not for** the settings of an app; use FormSection.

### Read-only metadata in a narrow Avalonia rail

Use the packaged `agent/recipes/avalonia/MetadataInspector.axaml` and its code-behind for grouped, read-only facts. Give the body a bounded column and height; do not set a minimum width on it. The section picker stays above the scroller and includes each section's count. Every row repeats its component context, preserves the field's casing, and opens with a click or keyboard. Its two-line preview opens to a selectable full path and value. The new `Vs.Detail.Inspect` Avalonia theme is opt-in: ordinary `Detail` rows keep their existing appearance.

Supply only the facts the viewer is allowed to disclose. The recipe does not fetch or filter private data, deduce rates, or interpret what a value means. The host owns large-data virtualization and preview/export actions. The DataInspector syntax example is not a data viewer.
