# Spec chips

The spec chip is the system's signature: a strip of labelled values in monospace, read like a product label. A chip only earns its place if every key means something the reader would ask about.

## Anatomy

A `dl.spec` holds one `div` per field. Each field is a `dt` key (9.5px mono, uppercase, `mute`) over a `dd` value (12.5px mono, `ink`). Fields are split by `line` hairlines; the strip has a `line-strong` border and `radius-sm` corners.

## The vocabulary

Use these keys, in this order, and no synonyms.

| Key | Value | Example |
| --- | --- | --- |
| LICENSE | SPDX id | MIT |
| SOURCE | Public or Private, and where | Public · GitHub |
| VERSION | Semver of the latest release | v0.3.4-alpha |
| CHANNEL | Stable or Prerelease, with dot | ● Prerelease |
| STATUS | Active, Paused, Archived, Live, with dot | ● Active |
| PLATFORM | What it runs on | Windows · Linux, macOS planned |
| KIND | For non-library units | Platform, Surface |
| BUILT ON | The fabric a surface is woven from | Akira |
| HOST | Where a hosted product lives | sen.vaporsoft.dev |
| STARTED / LAST RELEASE | Dates, `DD Mon YYYY` | 23 Mar 2026 |

On the studio level (a home hero) the same idea holds with studio facts: PRODUCTS, LICENSE (MIT · 4 of 6), SOURCE, STATUS (● Taking contract work).

## Sizes

- **Strip** (`.spec`): inline, wraps. Heroes and section footers.
- **Small** (`.spec.sm`): inside cards and code-window headers.
- **Fill** (`.spec.fill`, set `--n`): equal columns across a card. Product cards use three: LICENSE, VERSION, SOURCE.
- **Sheet** (`.spec.sheet2`): a 4-column grid, 2 on phones. The full spec sheet on a product page.

## Rules

- Status and channel carry a dot: `ok` for stable or active, `warn` for prerelease or paused, `mute` for archived. The word is always there too.
- Unknown values read `Not listed` with `dd.na`. Never leave a key empty.
- Don't put prose in a value. If it needs a sentence, it belongs in the body.
