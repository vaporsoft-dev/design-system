# NftyExport

An interactive example, not a reusable exporter. Select public sample tiles, filter them, then use **Save manifest** to choose a JSON file. Hidden selected samples still count; Clear removes all selections. Selection at the time of the click determines the file contents. The affirmative status appears only after the file is written and closed. Cancelling or failing leaves a neutral or error status. A browser without the save picker cannot save; the button stays disabled.

This writes only allowlisted sample IDs. It does not write artwork, package a Set, or publish anything. A real host supplies its own selection policy, projected export plan, authorization, writer and completion receipt. Filtering or hiding a tile is never a privacy boundary. A single-item viewer should keep the Gallery default, not copy this example's multi-selection. Sealed and public flows must never receive native-only values to render or serialize.
