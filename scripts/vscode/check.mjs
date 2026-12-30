// What is wrong with the parts for VS Code, one line each. scripts/check.mjs runs it.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { READABLE, THEMES, contrast } from '../build-tokens.mjs';

const hex = (rgb) => `#${rgb.map((v) => Math.round(v).toString(16).padStart(2, '0')).join('')}`;
const rgb = (colour) => [1, 3, 5].map((i) => parseInt(colour.slice(i, i + 2), 16));
/** `share` of the colour `over`, laid on the colour `under`. */
const mix = (under, over, share) => hex(rgb(under).map((v, i) => v * (1 - share) + rgb(over)[i] * share));

export function vscodeProblems(root) {
  const read = (file) => readFileSync(join(root, file), 'utf8');
  const problems = [];
  const tokens = new Map(JSON.parse(read('tokens/tokens.json')).color.tokens.map((t) => [t.name, t.value]));
  const { inside, inkInText, colors, space, corners, mini } = JSON.parse(read('platforms/vscode/editor-badge.json'));

  // A word in a badge can be read on both grounds of code, with the inside of the badge behind it.
  for (const [name, token] of Object.entries(colors)) {
    const colour = tokens.get(token);
    if (!colour) { problems.push(`editor-badge.json: ${name} points to ${token}, which is no colour`); continue; }
    for (const theme of THEMES) for (const ground of ['theme-ground', 'code-bg']) {
      const text = mix(colour[theme], tokens.get('code-ink')[theme], inkInText[theme]);
      const ratio = contrast(text, mix(tokens.get(ground)[theme], colour[theme], inside[theme]));
      if (ratio < READABLE) problems.push(`editor-badge.json: ${name} on ${ground} has a contrast of ${ratio.toFixed(2)} in ${theme}; text needs ${READABLE}`);
    }
  }

  // The web component is drawn with the same numbers.
  const css = read('css/src/95-parts.css');
  const says = (text) => { if (!css.includes(text)) problems.push(`95-parts.css: the editor badge needs "${text}" to match editor-badge.json`); };
  for (const theme of THEMES) says(`--editor-badge-inside:${Math.round(inside[theme] * 100)}%;--editor-badge-ink:${Math.round(inkInText[theme] * 100)}%`);
  for (const [name, token] of Object.entries(colors)) says(name === 'yellow' ? `.editor-badge{--b:var(--${token});` : `.editor-badge.${name}{--b:var(--${token})}`);
  says(`margin:0 -${space + 1}px;padding:0 ${space}px`);
  says(`.editor-badge.soft{border-radius:var(--radius-${corners.soft === 4 ? 'md' : '?'})}`);
  says(`width:${mini.size}px;height:${mini.size}px;margin:0;padding:0;font:600 ${mini.text}px/${mini.size - 2}px`);
  return problems;
}
