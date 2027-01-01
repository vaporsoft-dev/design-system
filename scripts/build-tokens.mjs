// Writes the colours and shadows of tokens/tokens.json into tokens/tokens.css, and checks them.
//
//   node scripts/build-tokens.mjs    part of npm run generate, build-storybook and storybook
//
// A colour with a job, such as code-string, takes its value from a ramp step or from another
// colour. `ref` in tokens.json names that colour for each theme, and `value` repeats what it is,
// so that a reader of the file needs nothing else. The two may never differ.
import { readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

export const THEMES = ['light', 'dark'];
// The names a theme for another program is made from: words in code, a terminal, a window.
const TEXT = /^(code-(?!bg$|bar$)|term-(?!black$)|theme-mute$)/;
export const READABLE = 4.5;

/** The contrast between two colours, from 1 to 21. */
export function contrast(a, b) {
  const light = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
    .map((c) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4))
    .reduce((sum, c, i) => sum + c * [0.2126, 0.7152, 0.0722][i], 0);
  const [low, high] = [light(a), light(b)].sort((x, y) => x - y);
  return (high + 0.05) / (low + 0.05);
}

/** What is wrong with the colours, one line each. */
export function tokenProblems({ color }) {
  const problems = [];
  const byName = new Map(color.tokens.map((t) => [t.name, t]));
  if (byName.size !== color.tokens.length) problems.push('tokens.json: two colours have the same name');
  for (const { name, value, ref = {} } of color.tokens) {
    for (const theme of THEMES) {
      if (!/^#[0-9a-f]{6}$/.test(value[theme])) problems.push(`tokens.json: ${name} is not #rrggbb in ${theme}`);
      if (!ref[theme]) continue;
      const source = byName.get(ref[theme]);
      if (!source) problems.push(`tokens.json: ${name} points to ${ref[theme]} in ${theme}, which is no colour`);
      else if (source.value[theme] !== value[theme]) problems.push(`tokens.json: ${name} is ${value[theme]} in ${theme}, but ${ref[theme]} is ${source.value[theme]}`);
    }
    if (!TEXT.test(name)) continue;
    for (const theme of THEMES) for (const ground of ['theme-ground', 'code-bg']) {
      const ratio = contrast(value[theme], byName.get(ground).value[theme]);
      if (ratio < READABLE) problems.push(`tokens.json: ${name} on ${ground} has a contrast of ${ratio.toFixed(2)} in ${theme}; text needs ${READABLE}`);
    }
  }
  return problems;
}

/** tokens.css with its two theme blocks written anew. The scales and text styles after them stay as they are. */
export function withColours(css, { color, shadow }) {
  const comment = ({ usage, ref }) => {
    const from = ref && [...new Set(THEMES.map((t) => ref[t]).filter(Boolean))].join(' / ');
    return ` /* ${from ? `${from}. ` : ''}${usage} */`;
  };
  const block = (selector, lines) => `${selector} {\n${lines.join('\n')}\n}\n`;
  const rest = css.indexOf('\n:root {\n');
  if (rest < 0) throw new Error('tokens.css has no ":root {" block after its themes');
  return '/* Vaporsoft clean-room — generated from tokens.json */\n'
    + block(':root, [data-theme="light"]', [
      ...color.tokens.map((t) => `  --${t.name}: ${t.value.light};${comment(t)}`),
      ...shadow.tokens.map((t) => `  --${t.name}: ${t.value};${comment(t)}`),
    ])
    + block('[data-theme="dark"]', color.tokens.map((t) => `  --${t.name}: ${t.value.dark};`))
    + css.slice(rest + 1);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const root = join(dirname(fileURLToPath(import.meta.url)), '..');
  const file = join(root, 'tokens/tokens.css');
  const tokens = JSON.parse(readFileSync(join(root, 'tokens/tokens.json'), 'utf8'));
  const problems = tokenProblems(tokens);
  if (problems.length) {
    console.error(problems.map((p) => `- ${p}`).join('\n'));
    process.exit(1);
  }
  writeFileSync(file, withColours(readFileSync(file, 'utf8'), tokens));
  console.log(`Tokens: ${tokens.color.tokens.length} colours, light and dark.`);
}
