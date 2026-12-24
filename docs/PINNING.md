## How pinning works

A released version never changes, and a commit never changes. A page that names one of them keeps loading the same files until you change its links.

```
https://cdn.jsdelivr.net/npm/@vaporsoft-dev/design-system@<version>/css/vaporsoft.min.css
https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system@<commit>/css/vaporsoft.min.css
```

[jsDelivr](https://www.jsdelivr.com/) serves both: a version from npm, or any commit of this repository. Use a version when there is one with what you need, and a commit for work that is not released yet. Write the full version (`0.0.2-alpha`) or the full 40 characters of the commit.

## Where to find them

- **Versions:** the [releases](https://github.com/vaporsoft-dev/design-system/releases), with the changes in [CHANGELOG.md](https://github.com/vaporsoft-dev/design-system/blob/main/CHANGELOG.md). npm and NuGet have the same versions.
- **This Storybook's commit:** the links above, and the commit chip in the bar of every component.
- **For tools:** `https://vaporsoft-dev.github.io/design-system/version.json` holds the commit, its date and the links. `starter.html` beside it is the starter page with that commit filled in.
- **An older commit:** the [commit history](https://github.com/vaporsoft-dev/design-system/commits/main).

## Don't

- Don't load the files from `vaporsoft-dev.github.io/design-system/` on a real site. Those are the live files, and they change with every push.
- Don't use `@main` or `@latest` in a link. They move, so they pin nothing.

## Or install the package

`npm install @vaporsoft-dev/design-system` pins the version in your lock file and puts the files on your own host. To copy files by hand, keep the folders as they are: `css/` loads its fonts from `../fonts/`.
