// Checks every components/<Name>/snippet.html against docs/SNIPPETS.md.
// Fails when a component has neither a snippet nor an entry in
// scripts/snippet-skip.json, or when a snippet uses showcase markup,
// demo states, inline styles, ids without a matching label, data-theme,
// scripts, comments, or a class that css/vaporsoft.css never defines.
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const css = readFileSync(join(root, 'css/vaporsoft.css'), 'utf8');
const defined = new Set([...css.matchAll(/\.(-?[_a-zA-Z][\w-]*)/g)].map((m) => m[1]));
const skip = JSON.parse(readFileSync(join(root, 'scripts/snippet-skip.json'), 'utf8'));
const SHOWCASE = /^(dual|one|ch9.*|pid|sgrid|spc|rw|cz7.*)$/;
const STATES = /^(is-hover|is-focus|is-active|is-focus-visible)$/;

const problems = [];
let checked = 0;
for (const name of readdirSync(join(root, 'components')).sort()) {
  const dir = join(root, 'components', name);
  if (!existsSync(join(dir, 'preview.html'))) continue;
  const file = join(dir, 'snippet.html');
  if (!existsSync(file)) {
    if (!skip[name]) problems.push(`${name}: no snippet.html and no entry in scripts/snippet-skip.json`);
    continue;
  }
  if (skip[name]) problems.push(`${name}: has a snippet and a skip entry`);
  checked++;
  const html = readFileSync(file, 'utf8');
  const say = (msg) => problems.push(`${name}: ${msg}`);
  if (!html.trim()) say('empty snippet');
  if (/<!--/.test(html)) say('has a comment');
  if (/<script/i.test(html)) say('has a script');
  if (/\sdata-theme=/.test(html)) say('sets data-theme');
  if (/@dsCard/.test(html)) say('has the showcase header');
  for (const [, s] of html.matchAll(/\sstyle="([^"]*)"/g)) {
    const decls = s.split(';').map((d) => d.trim()).filter(Boolean);
    if (decls.some((d) => !d.startsWith('--'))) say(`inline style "${s}"`);
  }
  const ids = [...html.matchAll(/\sid="([^"]+)"/g)].map((m) => m[1]);
  for (const id of ids) {
    const ref = new RegExp(`(for|aria-labelledby|aria-describedby|aria-controls|list|form|href|data-card|data-menu|data-opens)="[^"]*\\b#?${id}\\b`);
    if (!ref.test(html)) say(`id "${id}" that nothing points at`);
  }
  for (const [, list] of html.matchAll(/\sclass="([^"]*)"/g)) {
    for (const c of list.split(/\s+/).filter(Boolean)) {
      if (SHOWCASE.test(c)) say(`showcase class "${c}"`);
      else if (STATES.test(c)) say(`demo state class "${c}"`);
      else if (!defined.has(c)) say(`class "${c}" is not in vaporsoft.css`);
    }
  }
}
for (const name of Object.keys(skip)) {
  if (!existsSync(join(root, 'components', name, 'preview.html'))) problems.push(`${name}: skip entry for a component that doesn't exist`);
}
if (problems.length) {
  console.error(problems.join('\n'));
  console.error(`\n${problems.length} problem(s) in ${checked} snippets.`);
  process.exit(1);
}
console.log(`Snippets: ${checked} checked, ${Object.keys(skip).length} skipped, all clean.`);
