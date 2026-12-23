// Turns computed CSS colours and fonts into XAML resource references.
// A colour that is a token in both themes becomes {DynamicResource Vs.Brush.X},
// so it follows the theme. Anything else (color-mix, brightness filters,
// literal colours) becomes a derived brush with a light and a dark value,
// written into the colour dictionaries next to the tokens.

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { color, filtered } from './css.mjs';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const tokens = JSON.parse(fs.readFileSync(path.join(repo, 'tokens/tokens.json'), 'utf8'));
const pascal = (s) => s.replace(/(^|-)([a-z0-9])/g, (_, __, c) => c.toUpperCase());

export const argbOf = (c) => {
  if (!c) return null;
  const h = (n) => Math.round(Math.max(0, Math.min(255, n))).toString(16).padStart(2, '0');
  return ('#' + h(c[3] * 255) + h(c[0]) + h(c[1]) + h(c[2])).toUpperCase();
};

// Brand ramp tokens repeat other tokens' values, so prefer the semantic
// ones when two tokens share a light/dark pair.
const tokenPairs = new Map();
for (const t of tokens.color.tokens) {
  const pair = argbOf(color(t.value.light)) + argbOf(color(t.value.dark));
  if (!tokenPairs.has(pair)) tokenPairs.set(pair, `Vs.Brush.${pascal(t.name)}`);
}

const derived = new Map(); // key -> { light, dark }
const byPair = new Map(); // pair -> key

/** Light and dark CSS colour values (already computed) -> resource key, or null for transparent. */
export function brushKey(light, dark, name, filter) {
  const L = filtered(color(light, 'light'), filter?.light, 'light');
  const D = filtered(color(dark, 'dark'), filter?.dark, 'dark');
  if (!L || !D) return undefined;
  if (L[3] === 0 && D[3] === 0) return null;
  const pair = argbOf(L) + argbOf(D);
  if (tokenPairs.has(pair)) return tokenPairs.get(pair);
  if (byPair.has(pair)) return byPair.get(pair);
  let key = `Vs.Brush.${name}`;
  for (let n = 2; derived.has(key); n++) key = `Vs.Brush.${name}${n}`;
  derived.set(key, { light: argbOf(L), dark: argbOf(D) });
  byPair.set(pair, key);
  return key;
}

/**
 * A gradient or pattern brush with a light and a dark version (see paint.mjs
 * for the spec), written into the colour dictionaries like the derived
 * colours. Returns its key.
 */
export function paintKey(light, dark, name) {
  const pair = JSON.stringify([light, dark]);
  if (byPair.has(pair)) return byPair.get(pair);
  let key = `Vs.Brush.${name}`;
  for (let n = 2; derived.has(key); n++) key = `Vs.Brush.${name}${n}`;
  derived.set(key, { light, dark });
  byPair.set(pair, key);
  return key;
}

export const derivedBrushes = () => [...derived.entries()].sort(([a], [b]) => a.localeCompare(b));

// Font stacks from tokens -> Vs.Font.* keys.
const families = Object.entries(tokens.type.families).map(([k, v]) => [v.replace(/\s+/g, ''), `Vs.Font.${pascal(k)}`]);
export function fontKey(stack) {
  if (!stack) return null;
  const norm = stack.replace(/\s+/g, '');
  const hit = families.find(([v]) => v === norm);
  return hit ? hit[1] : null;
}

const WEIGHTS = { 100: 'Thin', 200: 'ExtraLight', 300: 'Light', 400: 'Normal', 500: 'Medium', 600: 'SemiBold', 700: 'Bold', 800: 'ExtraBold', 900: 'Black', normal: 'Normal', bold: 'Bold' };
export const fontWeight = (w) => (w ? WEIGHTS[String(w).trim()] ?? null : null);
