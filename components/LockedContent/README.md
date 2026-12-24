# LockedContent

Covers something, and says why and how to open it. What is covered can't be reached by Tab, the mouse or a screen reader.

- **Use it for** what comes with a tier or an account.
- **Not for** a secret. Something else for an empty page; use EmptyState.

What is covered is still in the page. So don't send what someone may not have yet: put a short preview there, and load the rest once it is open.

## Behaviour

It works without a script: `inert` keeps everything out. `vsLock.set(el, false)` from `js/vaporsoft.js` opens it and `vsLock.set(el, true)` covers it again.

## In apps

`<vs:LockedContent Title="For supporters" Reason="…" Action="See the tiers" ActionClick="…">` around the content. `IsLocked` opens it.
