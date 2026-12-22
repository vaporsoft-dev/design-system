# Motion

Motion shows where something came from, then gets out of the way. Every move below loops live.

| Token | Time | Use |
| --- | --- | --- |
| `dur-instant` | 80 ms | Press, toggle, copy tick |
| `dur-quick` | 140 ms | Hover, focus, tab underline |
| `dur-base` | 220 ms | Menus, tooltips, switches, drawers |
| `dur-slow` | 360 ms | Dialogs, toasts, the seal stamp |
| `dur-snap` | 600 ms | Section snap scroll |

Enter on `ease-out` `cubic-bezier(.2,.8,.2,1)`; move on `ease-std` `cubic-bezier(.6,0,.2,1)`. Leave faster than you came. Distances are short: 8 px for rises, 4% for scale. Under `prefers-reduced-motion`, every loop and transition stops and states change instantly.

**Brand moves.** The *seal stamp* (a hanko pressing down at -4°) marks something final: sent, released, verified. The *loom loader* walks the logo's carmine square around a 3 × 3 frame. The *scan line* is the clean-room's indeterminate progress.
