## How pinning works

Until 1.0 there are no tags or numbered releases, so a version is a commit. Every commit to `main` is a version you can pin.

A pinned link names the commit:

```
https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/vaporsoft.min.css
```

[jsDelivr](https://www.jsdelivr.com/) serves any file in this repo at any commit, and a commit's files never change, so the link always loads the same bytes. A site moves to a new version only when you change the commit in its links.

Use the full 40-character commit. Short ones work too, but a full one can never become ambiguous.

## Where to find a commit

- **This page:** the links above always use the commit this Storybook was built from.
- **Any component:** the commit chip in the bar copies the same tags.
- **For tools:** `https://vaporsoft-dev.github.io/design-system/version.json` holds the commit, its date and the pinned links. `starter.html` beside it is the starter page with that commit filled in.
- **Any older commit:** pick one from the [commit history](https://github.com/vaporsoft-dev/design-system/commits/main) and put it in the links.

## Don't

- Don't load the files from `vaporsoft-dev.github.io/design-system/` on a real site. Those are the live files, and they change with every push.
- Don't use `@main` in a jsDelivr link. It follows the branch and jsDelivr caches it, so it is neither pinned nor current.

## Or copy the files

To keep everything on your own host, download `tokens/tokens.css`, `css/vaporsoft.min.css` (or the parts you use) and `js/vaporsoft.js` from the commit you want and serve them yourself.
