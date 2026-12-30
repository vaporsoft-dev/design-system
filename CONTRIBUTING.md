# Working on the design system

How to run it, check it and make a release is in `README.md`. What a component has to follow is in `CLAUDE.md`.

## Branches and commits

- Small inline fixes are committed straight to `main`.
- Larger work gets a branch named `<type>/<short-description>`, such as `feat/date-field` or `fix/clipped-label`, in a git worktree of its own, and reaches `main` through a pull request.
- Commit often, in logical steps, and write the messages as Conventional Commits: `feat: add a date field`, `fix(xaml): keep the selection`.
- **Ask the owner before pushing commits.** Push only once they have approved.
- **Code written by an agent is merged only through a pull request that the owner has reviewed,** apart from small inline fixes. A pull request is merged once CI passes.
- CI itself needs no approval.

## Versions

- [Semantic Versioning 2.0.0](https://semver.org), strictly: `MAJOR.MINOR.PATCH`. Every package shares one version, `version` in `package.json`, set by hand, and `npm run xaml` copies it into the NuGet packages. The repository started at `0.0.0-alpha`.
- PATCH is for fixes that change nothing about how it is used. MINOR is for features that break nothing. MAJOR is for breaking changes. Below 1.0 a breaking change raises MINOR instead.
- A version may have a label: `-alpha`, then `-beta`, then `-rc`, then none. A repeated label is numbered from 2: `1.0.0-beta`, then `1.0.0-beta.2`.
- Raise the version in the same commit or pull request as the work, with its lines under `## <version>` in `CHANGELOG.md`.
- `scripts/version.mjs` runs in every build. It stops the build when the version breaks these rules, when `package.json`, `package-lock.json` and the NuGet props disagree, or when `CHANGELOG.md` has no section for the version. A release run also stops when the tag already points at another commit, or when the version is lower than one on npm or NuGet, or already there without its tag on this commit.

## Tags and releases

- The owner decides when there is a release. Nobody tags or releases without their word.
- Merging does not release. A pull request that raises the version says that a release has to follow, because until then nobody can install it. The guide on the website stays at the last released version meanwhile (`scripts/site-guide.mjs`).
- A tag is `v` and the version: `v0.9.0-alpha`. There is one for each version, on a commit of `main` that has that version. There are no other tags, also not for documentation or milestones.
- Each tag has one GitHub release with the tag as its title. It is a prerelease if the version has a label.
- The release run makes the tag, publishes the packages and makes the release: see Releases in `README.md`. It checks the version before anything else, and stops if it is wrong. `version-tag.yml` checks a tag that someone pushes by hand.
- Never use `--no-verify` to get round a hook.
- A published tag is never moved, renamed or deleted, and a release is never deleted.

## Protecting this repository

GitHub enforces these rules. `.github/rulesets/` has them, one file each:

- **main-history.json:** nobody can force-push to `main` or delete it, the owner included.
- **main-pull-request.json:** `main` changes only through a pull request whose `ci` check passed, with 0 approvals needed. The repository's admin may skip this for a small inline fix, and nobody else may.
- **version-tags-kept.json:** a tag that starts with `v` can be made, but nobody can change or delete it, the owner included.
- **version-tags-only.json:** a tag whose name isn't a version can't be made. The file lists every form a version can have, up to `v99.999.999` with labels up to `.99`.

`ci` passes only when every job that checks something has passed: the web and Avalonia one (`build`) and the WPF and WinUI one (`wpf`). A new job of that kind goes into its `needs` in `ci.yml`.

Releases are immutable too: the files and the tag of a published release can't be changed. This counts for releases made after it was turned on. GitHub still lets an admin delete a release, so that part is a rule for people.

The files do nothing by themselves. After changing one, change the rule on GitHub as well. To see what is on:

```sh
gh api repos/vaporsoft-dev/design-system/rulesets --jq '.[] | [.id, .name, .enforcement] | @tsv'
gh api repos/vaporsoft-dev/design-system/immutable-releases --jq .enabled
```

To turn on a rule that is missing, to replace one that is there, and to make releases immutable:

```sh
gh api -X POST repos/vaporsoft-dev/design-system/rulesets --input .github/rulesets/<file>
gh api -X PUT repos/vaporsoft-dev/design-system/rulesets/<id> --input .github/rulesets/<file>
gh api -X PUT repos/vaporsoft-dev/design-system/immutable-releases
```

Read the rules back afterwards. Never weaken or switch off one to get something merged, and never try the tag rules out by pushing a tag: one that gets through can't be deleted.
