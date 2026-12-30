<!-- Vaporsoft clean-room design system. One file, for any editor, wiki or AI tool. Generated 21 Dec 2026. -->

# Vaporsoft clean-room

Vaporsoft makes open-source developer and design tools. This system dresses them in a sterile, flat "clean-room" look: white and ink grounds, 1px hairlines, labelled spec data in monospace, and one carmine accent, with kanji marks carrying the studio's Neo-Japanese character.

Start here, then read **Spec chips**, **Code windows**, **Layout** and **Using it elsewhere**. Components are grouped into 12 sections, each with subsections; every card follows the page’s Light and Dark switch. This is the one source for every Vaporsoft interface: the site, NFTY, Kata, Akira tools and Sen.

## Principles

1. **Borders, not shadows.** Panels are flat fills with a 1px `line-strong` border. Only things that sit above the page float (`shadow-lift`): menus, popovers, the command palette, dialogs, drawers and toasts.
2. **One accent.** `carmine` marks the single most important thing in view: the primary button, a link, the active tab, a keyword, the S in the wordmark. Never two carmine fills side by side.
3. **Data is labelled.** A value never stands alone. It sits under a mono key in a spec chip (`LICENSE` `MIT`), so a glance reads like a lab sheet.
4. **One screen, one idea.** Pages are stacks of full-viewport sections that snap. Each section has an id row, a kanji, a title and one block of content.
5. **Kanji as wayfinding.** Each section and product owns its kanji from vaporsoft.dev, shown in carmine beside the title. Use only these for sections and products (the interface set is under The clean-room language): 仮想 Vaporsoft (virtuality), 織 the loom (products), 彰 Akira, 形 Kata, 銭 Sen, 極 Kiwame, 寄 Donate, 印 Icons and product marks, 色 Palette, 問 Contact, 壁紙 Wallpapers, 帯 Headers, 札 Cards, 符 Favicons, 章 Section marks, 階 Ramp, 索 Files, 概要 About, 構成 Built with, 文書 Readme, 目次 Contents, 注記 Notes, 履歴 Activity, 版 Versions. Mark kanji that are read with `lang="ja"`, decorative ones with `aria-hidden="true"`.

## Content fundamentals

- **Voice:** plain, exact, quietly confident. Say what a tool does in one line ("Lossless SVG to PNG, rasterized by a real browser engine."). No hype words.
- **Case:** sentence case for headings and buttons in source; buttons and labels render uppercase through CSS, so write "Explore products", not "EXPLORE PRODUCTS".
- **Numbers:** real and dated. A stat block always carries its source and date ("Summed from the GitHub-synced product pages, 21 Dec 2026").
- **Unknowns:** show them. A spec value you cannot confirm reads `Not listed` in `mute`, never a guess.
- **Ids:** short mono codes give structure: `U-01` for product units, `PF-01` for a process flow, `F-01` for a file, `01 / 06` for a section. Keep them stable once published.

## Colour

Two themes, light first. Ground colours alternate per section: `bg`, then `alt` (a cool near-neutral paper in light, near-ink in dark).

| Role | Token | Light | Dark |
| --- | --- | --- | --- |
| Page ground | `bg` | #ffffff | #050608 |
| Alternate band | `alt` | #f5f5f3 | #0a0b0e |
| Panel | `panel` | #ffffff | #0f1014 |
| Inset well | `well` | #fafaf9 | #08090c |
| Text | `ink` | #07080b | #f2ede6 |
| Body on bands | `soft` | #45464b | #b9b3aa |
| Keys, captions, ids | `mute` | #6b6d73 | #8f8b84 |
| Hairline | `line` / `line-strong` | #e7e7e4 / #d4d4d0 | #1d1e24 / #2c2d35 |
| Accent text | `carmine` | #a11f31 | #e5566b |
| Accent fill | `carmine-fill` | #a11f31 | #b8283b |
| Accent wash | `carmine-tint` | #f7e9ea | #1f0f15 |
| States | `ok` / `warn` | #067647 / #b54708 | #47cd89 / #fdb022 |

The dark ground is `brand-ink-deep` (#050608), a step darker than ink, and every dark icon tile uses the same colour so marks sit flush on the page. The brand colours themselves (`brand-ink` #07080b, `brand-paper` #f2ede6, `brand-graphite` #121318 and the carmine ramp `carmine-50` to `carmine-800`) stay fixed across themes. Use them for marks and swatches, not for text.

A theme for another program, such as a code editor or a terminal, has a palette of its own (**ThemePalette**): a second ramp, `ink-50` to `ink-700`, and the names `code-`, `term-` and `theme-`, which point to steps of the two ramps and to the colours above.

Every text pairing above passes 4.5:1 in both themes. Status is never colour alone: a dot always sits beside a word (`Active`, `Prerelease`).

## Type

| Family | Token | Use |
| --- | --- | --- |
| Michroma | `font-display` | The wordmark and product names set as titles (AKIRA). Wide tracking (0.14em to 0.22em). Never for running text. |
| Space Grotesk | `font-heading` | Headings, numbers in stat blocks, buttons. Weight 600, tight tracking. |
| Inter | `font-body` | Running text, 16px on 1.6. |
| JetBrains Mono | `font-mono` | Spec keys and values, ids, code. Keys at 9.5 to 10.5px, uppercase, tracked 0.12em to 0.14em. |
| Noto Sans JP | `font-kanji` | Kanji marks, bold, as on vaporsoft.dev. Weight 700, carmine beside titles. |

All five are free, under the SIL Open Font License 1.1, and come with the packages.

## Space, radius and lines

- A 4px grid (`space-1` to `space-32`). Panels pad at `space-4` to `space-6`; sections pad at `space-16` to `space-24`.
- Corners are square or nearly so: 0 for selection and rows, `radius-sm` (2px) for chips, buttons, inputs, switches and avatars, `radius-md` (4px) for panels and code windows, `radius-lg` (6px) for dialogs, `radius-xl` (8px) for the large product mark. `radius-round` (50%) is kept for radios and status dots only. There is no pill radius, because nothing in the system is pill shaped.
- Two hairline weights only: `line` inside a panel, `line-strong` around it.

## Logo

The mark is 仮想 ("virtual", the meaning behind Vaporsoft) on a paper or ink tile, with a carmine vertical bar on the left and a small carmine square top right. The wordmark is VAPORSOFT in Michroma with a carmine S. Both are outlined vectors, so they render the same everywhere.

| Asset | Use | Minimum |
| --- | --- | --- |
| Mark | App icons, avatars, footers, social cards | 64px |
| Icon | Headers and toolbars beside the wordmark | 24px |
| Favicon | Browser tabs and anything 16 to 32px: one kanji, 仮 | 16px |
| Lockup | Site headers: icon plus wordmark | 24px tall |
| Wordmark | Hero titles and print | 120px wide |

Files are in **Logos**, as SVG and PNG in light and dark. For a page that switches theme, use the inline **Logo** component, whose fills follow the tokens. Keep clear space of one bar width around the mark. Don't recolour the bar or square, stretch the tile, or set the wordmark in any other face.

## Iconography

Glyphs are drawn on a 24 grid with 2 px padding, a 1.5 stroke (2 at 16 px), square caps, mitred joins, 2 px gaps and square dots, in `currentColor` (full rules in `ICONS.md` and the GlyphRules card). Product marks follow the logo's grammar: a tile with the bar, the square and one glyph (a kanji where the product has one).

Icon and mark colours: light tiles are `brand-paper` #f2ede6 with `brand-ink` #07080b glyphs; dark tiles are `brand-ink-deep` #050608 (the dark page ground) with `brand-paper` #f2ede6 glyphs. The bar, the square and the one accent fill are always carmine #a11f31, in both themes. Kanji are Noto Sans JP Bold, as on vaporsoft.dev.

## Accessibility

- Text 4.5:1 or better on its ground in both themes; borders and focus rings 3:1.
- Focus: a 2px `carmine` outline, 2px offset, on everything focusable.
- Touch: on a page made for fingers, the target is 44px tall. The control keeps its size (32px, or `lg` at 40px) and the row or the space around it makes the rest. In a desktop app the control itself is the target.
- Snap scrolling relaxes to proximity on short or narrow screens, and every animation stops under reduced motion.

## Component map

182 cards in 12 sections, in this order on the page. Each section opens with a section card (Foundations, Iconography and so on) that lists its subsections; those opening cards are headers, not components. Every card shows one theme and follows the page’s Light and Dark switch, and opens with its section, subsection, plate id and a one-line summary.

- **01 Foundations** (基, `Foundations`): Brand: Logo, ProductMark, Seal, StateMark, Motifs, Swatch; Colour: Palette, Contrast, ThemePalette; Type and kanji: TypeScale, KanjiSet; Space and form: Spacing, Grid, Divider, CornersDepth; Motion: Motion, MotionKit, MotionSets
- **02 Icons and glyphs** (印, `Iconography`): Rules: IconRules, GlyphRules; Glyphs: GlyphsInterface, GlyphsNavigation, GlyphsEditing, GlyphsFiles, GlyphsCommunication, GlyphsMedia, GlyphsDevices, GlyphsCharts, GlyphsDevelopment, GlyphsStatus, GlyphsSecurity, GlyphsCommerce, GlyphsPeople, GlyphsTime, GlyphsLayout, GlyphsVaporsoft; File icons: FileIconsCode, FileIconsExecutables, FileIconsData, FileIconsDocuments, FileIconsImages, FileIconsMedia, FileIconsArchives, FileIconsSystem, FileIconsSecurity; Folders, places and apps: FolderIcons, PlaceIcons, AppIcons; Brand graphics: BrandBanners
- **03 Actions** (動, `Actions`): Buttons: Button, ButtonKit, ButtonGallery, ButtonGroup, CopyButton; Links and keys: Link, Kbd, ThemeToggle; Buttons that ask first: HoldButton, ConfirmButton
- **04 Controls** (器, `Controls`): Control kit: ControlKit, ControlSizes, ControlStates
- **05 Forms** (書, `Forms`): Text entry: TextField, TextArea, SearchField, CodeInput, NumberStepper; Choices: Choice, Select, Slider, DatePicker, ColorPicker, TagInput; Form layout: FormSection, FileDrop; Ranges, sizes and colours: RangeSlider, SizeField; Search, keys and paths: Combobox, ShortcutRecorder, PathField, UnitField
- **06 Navigation** (道, `Navigation`): Site: Header, Footer, TableOfContents; In page: Tabs, Accordion, Breadcrumb, Stepper; Paging and filters: Pager, Pagination, FilterBar
- **07 Data** (数, `Data`): Tables and lists: Table, List, DetailList, TreeView, ViewTypes; Charts and figures: Chart, ChartKit, StatBlock, LanguageBar, SpecChip, FlowDiagram; Status and progress: StatusIndicator, Progress, Loader, LoaderKit, Skeleton, EmptyState; Activity and people: ActivityList, Timeline, Avatar, Tooltip, CompareSlider; Pictures and 3D: PixelCanvas, Gallery, ViewFrame; Order: Reorder
- **08 Badges and tags** (標, `Badges`): Badges and tags: Badge, Tag, LanguageChip, PlatformBadge, RepoBadge, EditorBadge
- **09 Cards** (札, `Cards`): Content cards: FeatureCard, MediaCard, AssetCard, ProfileCard, Callout, HoverCard; Product and release: ProductCard, ProductLoom, ReleaseCard, TierCard, DownloadRow; Choices, packages and offers: ChoiceCards, PackageCard, TipPanel, LockedContent
- **10 Windows and surfaces** (窓, `Surfaces`): Windows and panes: AppWindow, WindowChrome, ChromeParts, Panel, SplitPane, Sidebar, Inspector, Scrollbar; Bars: Toolbar, StatusBar; Overlays: Dialog, FilePicker, Drawer, Popover, Menu, CommandPalette, ShortcutSheet; Messages: Banner, Notice, Toast, NotificationCentre, UpdatePrompt
- **11 Code** (符, `Code`): Code blocks: CodeWindow, InlineCode, DiffView; Shell: Command, Terminal; Documents and data: ReadmeView, DataInspector, CompareView
- **12 Layouts and pages** (構, `Layouts`): Page structure: SectionHead, SnapSection; Templates: AppShell, DocsPage, SettingsScreen, ErrorScreen, FirstRun; Product examples: ProductIndex, ReleasePage, KataConsole, NftyExport, SenCreator, SignInFlow

## Scales

- **Space**: a 4 px grid. Gaps 4 · 8 · 12 · 16 · 24 · 32; panels pad 16 to 24; specimen plates pad 24 · 32. Nothing sits on 6, 10, 14 or 18.
- **Type**: mono 10 (tracked capitals) · 11 · 12 · 13; Inter 12 · 13 · 14 · 16; Space Grotesk 13 · 16 · 20 · 24 · 32 · 40 and up. Nothing on half pixels.
- **Controls**: one scale, `--vs-h-xs` 24 · `--vs-h-sm` 28 · `--vs-h-md` 32 (default) · `--vs-h-lg` 40. Padding is half the height, icon buttons are squares, switch tracks are twice the height less 4 px. 20 is for badges, keys and repo badges, which are not controls. Nothing interactive is shorter than 24 or taller than 40, and a button, a field and a select in one row always share a height.
- **Radius**: 0 for selection and rows; 2 (`radius-sm`) for controls, chips, switches, avatars and keys; 4 (`radius-md`) for cards and windows; 6 (`radius-lg`) for dialogs; 8 (`radius-xl`) for the large product mark. `radius-round` (50%) is only for radio buttons and status dots. There is no pill.
- **Selection**: one language everywhere: a faint ink wash and a 2 px carmine edge, square, never a pink fill or a pill.
- **Focus**: one language everywhere, a 2 px carmine line 2 px outside; fields turn their own border carmine instead.

## Motion

Five durations (`dur-instant` 80, `dur-quick` 140, `dur-base` 220, `dur-slow` 360, `dur-snap` 600 ms) and two curves (`ease-out` to enter, `ease-std` to move). The Motion card plays the core moves live and MotionKit sixteen more (count up, type out, brush reveal, loom weave, seal draw, ping, reorder, focus walk and others). MotionSets offers four sets for busy, done, error and enter (Loom 仮, Scan 走, Ticks 点, Quiet 静): each product picks one and uses it everywhere. Busy links never wave; a short segment runs along the underline. Under reduced motion everything stops.

## Charts and views

LoaderKit covers eleven ways to show waiting, from the 2 px page rail to the splash. ChartKit draws thirteen chart kinds in one hand: hairline grids, mono 9 px labels, square markers, flat fills, carmine for the series that matters. ViewTypes shows one dataset as list, grid, table, board, timeline and gallery, all sharing the one selection language. DetailList covers leader, spec sheet, stat strip, property sheet, event list and dense forms.

## The clean-room language

The sterile half: specimen plates with crop marks and a 16 px dot field, mono labels numbered `01 02 03` in carmine, document ids on panels (`PF-01`, `REF 7F2C`, `S-01`) and on every specimen plate (`VS-DT-12`: group code and number), dotted leaders for specs, rulers and dimension lines, a blueprint grid for construction views, and schematic wiring for flows. Every control, dot and selection is square, and so are the gauges: the loom meter fills nine squares where a ring would sit, share bars replace donuts, and the spinner is a turning square.

The Japanese half: a kanji for every section and product, the 明 and 暗 marks that label light and dark, and the hanko **seal**, the one warm gesture, pressed at -4° to mark something final (済 done, 版 released, 検 verified). The **loom loader** fills a 3 × 3 frame with the logo's carmine, one square at a time in reading order.

Beyond the 23 site kanji, the interface uses a short fixed set: 明 light, 暗 dark, 済 done, 版 release, 検 verified, 新 new, 迷 not found, 断 offline, 壊 crash, 問 question. Add no others without a reason a reader would understand.

## Status colours

Status never borrows the brand carmine. `ok` (jade), `warn` (signal amber), `danger` (signal red) and `info` (cobalt) are clean, saturated signals used as small marks, each with a near-white `-tint` ground for notices and banners. Notices are framed on all four sides, with the state colour as a 2 px edge. Diffs use `diff-add` and `diff-del`. Charts take `chart-1` to `chart-6` in order, carmine first. Every pair passes 4.5:1 in both themes; the Contrast card shows them.

## Icons

Glyphs and icons each have their own group, one card per category, so the sidebar is the index. Both follow `ICONS.md`, written after reading the icon guides of Apple, Microsoft Fluent, GNOME, IBM Carbon, Lucide and Tabler.

- **Glyphs**: 451 glyphs in 16 categories on the 24 grid. One stroke, square caps, mitred joins, 2 px gaps, square dots and square nodes. Shared parts (page, folder, user, node, arrowhead) are drawn once and reused. `currentColor`, so ink on light and paper on dark.
- **Files**: 135 types in nine families. A sheet, a fold in the family colour, a glyph of its own for every type and the extension in mono. Three masters: 64, 32 and 16. Each family colour is tuned twice, a deep tone for light and a bright tone for dark.
- **Folders and places**: flat back plate and front panel with one emblem in paper; drives and devices drawn front on in ink with the carmine status square.
- **Apps**: one master per product (ink plate, product kanji, product colour square) on the macOS, Windows and Linux plates.
- **Banners** moved to the Brand group.

Every icon ships as a light set and a dark set in the project's `vaporsoft-icons/v3` folder and `vaporsoft-icons-v3.zip`, with an `index.html` page to browse them by section, search by name and switch sets.

## Badges, file types and tags

- **File type badge**: 67 types in seven families (code cobalt, executables carmine, data jade, documents slate, images violet, media teal, packages amber). One SVG frame: a page with a solid fold in the family colour, a tinted plate with crop marks, a duotone 16 px glyph unique to the type, and a full-width foot with the extension. Sizes 20, 40, 60 and 80.
- **Repo badge**: shields-style label and value halves in five styles (flat, flat-square, for-the-badge, outline, social), coloured by meaning: jade passing, amber 70–89% coverage, carmine failing, cobalt versions, violet package feeds, slate facts. A README header shows them in use.
- **Badge**: six meanings, each with a colour and a kanji (安 stable, 試 beta, 誤 failing, 予 preview, 版 release, 稿 draft), in soft, solid, outline, kanji plate, edge, notched and serial forms, with dots, glyphs, counts, split version badges and removable filters.
- **Avatar**: square, tinted from the name, or a mirrored loom mark generated from the account id; square presence marks, a jade 検 tile for verified, a carmine ring while speaking, overlapping groups and people rows.
- **Language chip**: GitHub linguist colours as a dot, name and share.
- **Tag**: `#topic` chips; carmine outline when selected, with a remove X when editable.

## Desktop apps

NFTY, Kata and the Akira tools share one frame in six chromes: Plate for Windows (cells split by hairlines, a carmine frame), Shoji for macOS (three square lights, and a side panel that runs up through the bar), Perch for Linux (square plates, the pages in the middle), Selvedge (a dark spine with the name down it), Vaporsoft Studio (an ink bar in both themes) and compact Tool windows. What an app adds to its bar, from the app menu to snap layouts, is a part of its own (ChromeParts) that takes the looks of the chrome it stands in. Beside them are Sidebar, Toolbar, Status bar, Inspector and Split pane. The Templates group shows them assembled: App shell (NFTY library), Settings, Docs page (Kata), First run and Error screens (迷 404, 壊 crash).

## Figma

The Figma file "Vaporsoft" holds the foundations so far: Primitives, Theme Light and Dark, Space and radius variables, 25 text styles, effect styles, and the Cover, Palette, Type, Kanji, Space, Lines, Icons and Access sheets, plus the 68 UI glyphs and 47 solid plates as components. The free plan’s monthly limit stopped the build there. Next month, the components in this document are rebuilt there so Figma matches this document one to one. Until then, this document is the source of truth.

## Spec chips

The spec chip is the system's signature: a strip of labelled values in monospace, read like a product label. A chip only earns its place if every key means something the reader would ask about.

### Anatomy

A `dl.spec` holds one `div` per field. Each field is a `dt` key (9.5px mono, uppercase, `mute`) over a `dd` value (12.5px mono, `ink`). Fields are split by `line` hairlines; the strip has a `line-strong` border and `radius-sm` corners.

### The vocabulary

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

### Sizes

- **Strip** (`.spec`): inline, wraps. Heroes and section footers.
- **Small** (`.spec.sm`): inside cards and code-window headers.
- **Fill** (`.spec.fill`, set `--n`): equal columns across a card. Product cards use three: LICENSE, VERSION, SOURCE.
- **Sheet** (`.spec.sheet2`): a 4-column grid, 2 on phones. The full spec sheet on a product page.

### Rules

- Status and channel carry a dot: `ok` for stable or active, `warn` for prerelease or paused, `mute` for archived. The word is always there too.
- Unknown values read `Not listed` with `dd.na`. Never leave a key empty.
- Don't put prose in a value. If it needs a sentence, it belongs in the body.

## Code windows

Code and commands get their own object: a window with a title bar, not a grey box. It reads as a clean-room instrument panel.

### Parts

1. **Title bar** (`code-bar` ground, 38px): three 7px squares (the first carmine), the file or shell name in mono `soft`, a language tag, and a **Copy** button.
2. **Tabs** (optional): for alternatives of the same thing (.NET CLI, PackageReference, Program.cs). The active tab gets a 2px carmine underline and the code ground. Arrow keys move between tabs.
3. **Body**: 13px mono on 1.7, line numbers in a gutter that copy ignores. One line may be highlighted (`.l.hl`: `carmine-tint` wash and a 2px carmine edge) to show the line that does the work.
4. **Footer** (optional): uppercase mono facts split by dots, with an `ok` tick for a passing state, and one right-aligned note.

A one-line **Command** is the compact form: a `$` prompt in carmine, the command, and a Copy button flush right. Use it for install lines.

### Syntax palette

| Token | Light | Dark | Marks |
| --- | --- | --- | --- |
| `code-keyword` | #a11f31 | #e5566b | keywords, commands |
| `code-string` | #3f5674 | #9fb1c7 | strings |
| `code-type` | #641a26 | #e2c6c3 | types, classes, JSON keys |
| `code-func` | #801c2b | #d39ea1 | functions |
| `code-number` | #263a55 | #c3cddc | numbers, versions |
| `code-comment` | #5a687b | #7f8ca0 | comments, terminal output |

Carmine colours the language, the cool ink ramp its values and comments. These six are part of the theme palette, which has more names for a highlighter that tells more kinds of word apart: see **ThemePalette**.

Highlighting is hand-marked with spans (`.k .s .t .f .n .c`) or produced by any highlighter that maps to these six roles (Shiki and Prism themes are a direct mapping).

### Copy behaviour

Copy takes the visible tab's lines without line numbers, prompts (`.p`) or output lines (`.o`). The button reads **Copied** for 1.5 seconds, or **Select to copy** when the clipboard is blocked.

## Layout and snap sections

### The page is a stack of screens

Every page is a column of `section.sec` blocks, each at least one viewport tall (`100dvh`), that snap as the reader scrolls. The document scroller sets `scroll-snap-type: y mandatory` on screens at least 820px wide and 640px tall, and `proximity` everywhere else so long content never traps a phone.

Each section has:

- an **id row** pinned under the header: `01 / 06 · Studio` on the left in mono with the number in carmine, a document id on the right (`VS-001 · REV 26.12`). On phones it becomes static and drops the right side.
- a **section head**: the kanji in carmine (`font-kanji`, 40 to 60px), a mono label above the title, the title in `font-heading`, an optional one-line lead.
- one block of content, vertically centred.

Grounds alternate `bg`, `alt`, `bg`. The last section holds the footer at its foot and drops snapping on its bottom edge.

### The pager

A fixed column of hairline ticks on the right edge, one per section. The current one grows to 28px and turns carmine; hovering shows `02 · Products`. Hidden under 820px.

### Header

64px, fixed, `bg` at 88% with a blur, one `line` hairline below. Lockup left; nav links (12px, uppercase, tracked 0.1em) right; the current section's link gets a carmine underline; one primary `sm` button; a theme toggle; a menu button under 900px.

### Grid

Content width 1240px with `clamp(16px, 4vw, 48px)` gutters. Cards sit in a 3, 2, 1 column grid (breaks at 1000px and 620px). Two-column splits collapse at 900px.

### Long reading

Documentation and manuals opt out of snapping: give their container `scroll-snap-type: none` and use a sticky table of contents. Snap is for presenting; reading flows.

## Using it elsewhere

The tokens, styles and icons are plain files, so other tools can read them.

| File | For | What it holds |
| --- | --- | --- |
| `tokens/tokens.css` | Any website | The tokens as CSS variables. `data-theme` on `<html>`, or on a wrapper, picks light or dark. |
| `tokens/tokens.json` | Scripts and other tools | The same tokens as data, with both themes. |
| `css/vaporsoft.min.css`, `css/parts/` | Any website | Every component, or one file per component. |
| `icons/` | Any tool that opens SVG | Glyphs in the text colour, and in ink and paper for design tools; file, folder, place and app icons in light and dark. |
| `icons/glyphs.svg` | Websites | Every glyph in one file, drawn by name. |
| `icons/apps/ico`, `icons/apps/png` | Installers and desktop apps | App and tray icons. |
| `platforms/xaml/` | WPF, WinUI 3 and Avalonia | The tokens, icons and controls in XAML. Each has a NuGet package. |
| `platforms/vscode/` | Extensions for VS Code | The theme's colours under the names of this system, the numbers of the EditorBadge, and the four marks of a commit as an icon font. |
| `agent/llms.txt`, `agent/index.json` | AI agents | A short guide, and every component and icon as data. |
