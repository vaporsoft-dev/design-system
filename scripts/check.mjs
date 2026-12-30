// Checks the repo before a build ships: every component folder sits in
// scripts/sections.json exactly once, icons carry no metadata, every install command works as written, and everything that
// scripts/generate-stories.mjs and scripts/xaml/generate.mjs write is committed as generated.
// Run after `npm run generate` (CI does).
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';
import { tokenProblems } from './build-tokens.mjs';
import { svgBounds } from './svg-bounds.mjs';
import { vscodeProblems } from './vscode/check.mjs';
import { windowProblems } from './windows/check.mjs';
import { wpfChromeProblems } from './xaml/check-wpf-chrome.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const problems = [];

// Cover is the Overview page's hero and is placed by the generator itself.
const placedByGenerator = new Set(['Cover']);
const sections = JSON.parse(readFileSync(join(root, 'scripts/sections.json'), 'utf8'));
const listed = sections.flatMap(([divider, , , , subs]) => [divider, ...subs.flatMap(([, cards]) => cards)]);
const seen = new Map();
for (const name of listed) seen.set(name, (seen.get(name) || 0) + 1);
for (const [name, n] of seen) if (n > 1) problems.push(`${name} is listed ${n} times in scripts/sections.json`);

const folders = readdirSync(join(root, 'components'), { withFileTypes: true })
  .filter((d) => d.isDirectory()).map((d) => d.name);
for (const name of folders) {
  if (!existsSync(join(root, 'components', name, 'preview.html'))) problems.push(`components/${name}/ has no preview.html`);
  if (!seen.has(name) && !placedByGenerator.has(name)) problems.push(`components/${name}/ is missing from scripts/sections.json`);
}

// A colour that points to another one is that colour, and the words of a theme can be read.
problems.push(...tokenProblems(JSON.parse(readFileSync(join(root, 'tokens/tokens.json'), 'utf8'))));

// The badge for words in an editor can be read, and looks the same on the web and in VS Code.
problems.push(...vscodeProblems(root));

// Icons ship as plain SVG: no embedded metadata blocks, such as the c2pa
// provenance manifests that once made up most of each file's size.
const svgs = [];
(function walk(dir) {
  for (const e of readdirSync(dir, { withFileTypes: true })) {
    const p = join(dir, e.name);
    if (e.isDirectory()) walk(p); else if (e.name.endsWith('.svg')) svgs.push(p);
  }
})(join(root, 'icons'));
const heavy = svgs.filter((p) => /<metadata|xmlns:c2pa/.test(readFileSync(p, 'utf8')));
if (heavy.length) problems.push(`${heavy.length} icons carry a <metadata> block; remove it (first: ${heavy[0].slice(root.length + 1)})`);

// Nothing an icon draws, stroke caps and mitres included, may reach past its
// viewBox: an <svg> cuts it off there (docs/ICONS.md: 24 grid, 2 px padding).
for (const p of svgs) {
  const text = readFileSync(p, 'utf8');
  if (/\stransform=/.test(text)) { problems.push(`${p.slice(root.length + 1)} uses transform, which the bounds check can't follow`); continue; }
  for (const v of svgBounds(text)) {
    const cut = Object.entries(v.past).filter(([, n]) => n > 0.01);
    if (cut.length) problems.push(`${p.slice(root.length + 1)} draws past its viewBox (${cut.map(([side, n]) => `${side} ${n}`).join(', ')}) and is cut off`);
  }
}

// Every icon a search word points to exists, and no word hides an icon of that name.
const glyphNames = new Set(JSON.parse(readFileSync(join(root, 'icons/manifest.json'), 'utf8')).icons.filter((i) => i.set === 'Glyphs').map((i) => i.name));
for (const [word, names] of Object.entries(JSON.parse(readFileSync(join(root, 'icons/words.json'), 'utf8')))) {
  if (glyphNames.has(word)) problems.push(`icons/words.json: "${word}" is an icon of its own`);
  for (const name of names.split(' ')) if (!glyphNames.has(name)) problems.push(`icons/words.json: "${word}" points to "${name}", which is no glyph`);
}

// The hand-written WPF chrome: resource keys, template names and VsChrome members (WPF can't load it on Linux).
problems.push(...wpfChromeProblems(root));

// Every chrome and part of a window is in the window explorer, in the CSS and in the apps, and can be drawn.
problems.push(...windowProblems(root));

// Every install command works as written. NuGet refuses one without a version or --prerelease while there are only
// alphas, betas and rcs, and the guide names the version of the package it is in, for every platform.
const { version } = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8'));
for (const file of execFileSync('git', ['ls-files', '*.md', '*.mdx'], { cwd: root, encoding: 'utf8' }).trim().split('\n')) {
  if (file === 'CHANGELOG.md') continue;
  const text = readFileSync(join(root, file), 'utf8');
  const guide = file === 'agent/guide.md';
  for (const [command, rest] of text.matchAll(/dotnet add package Vaporsoft\.DesignSystem\.\w+([^`\n]*)/g)) {
    if (guide ? rest !== ' --version {{version}}' : version.includes('-') && !/ --(prerelease|version \S)/.test(rest)) problems.push(`${file}: "${command}" needs ${guide ? '--version {{version}}' : '--prerelease'}`);
  }
  if (guide) for (const [command] of text.matchAll(/(?:npm install|npx -p) @vaporsoft-dev\/design-system(?!@\{\{version\}\})/g)) problems.push(`${file}: "${command}" needs @{{version}}`);
}

// Generated files must match what the generator writes from the sources.
const drift = execFileSync('git', ['status', '--porcelain', '--', 'tokens/tokens.css', 'stories/generated', 'css/vaporsoft.css', 'css/vaporsoft.min.css', 'css/parts',
  'components', '.storybook/order.json', 'icons/manifest.json', 'platforms/xaml', 'scripts/windows', 'agent'], { cwd: root, encoding: 'utf8' }).trim();
if (drift) problems.push(`generated files are out of date; run npm run generate and commit:\n${drift}`);

if (problems.length) {
  console.error(problems.map((p) => `- ${p}`).join('\n'));
  process.exit(1);
}
console.log(`Checks passed: ${folders.length} components, ${svgs.length} clean icons inside their viewBox, generated files up to date.`);
