// Checks the WinUI 3 dictionaries without Windows: Base, Controls, Kit and Files are well-formed and name only keys that
// exist.
// On Windows, scripts/xaml/winuicheck runs the controls and the sample app: npm run check:winui
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { DRAWN } from './kit-drawn.mjs';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const dir = path.join(repo, 'platforms/xaml/winui');
const read = (f) => fs.readFileSync(path.join(dir, f), 'utf8');
const errors = [];
const fail = (m) => errors.push(m);

// ---------- well-formed ----------
function wellFormed(text, file) {
  const stack = [];
  const re = /<!--[\s\S]*?-->|<\?[\s\S]*?\?>|<(\/?)([A-Za-z_][\w:.-]*)((?:\s+[\w:.-]+\s*=\s*(?:"[^"]*"|'[^']*'))*)\s*(\/?)>|<|&(?![a-zA-Z]+;|#\d+;|#x[0-9a-fA-F]+;)/g;
  let m;
  while ((m = re.exec(text))) {
    const line = text.slice(0, m.index).split('\n').length;
    if (m[0].startsWith('<!--') || m[0].startsWith('<?')) continue;
    if (m[0] === '<') { fail(`${file}:${line}: a tag that doesn't parse`); continue; }
    if (m[0] === '&') { fail(`${file}:${line}: a bare &`); continue; }
    const [, close, name, attrs, self] = m;
    const seen = new Set();
    for (const a of attrs.matchAll(/([\w:.-]+)\s*=\s*(?:"[^"]*"|'[^']*')/g)) {
      if (seen.has(a[1])) fail(`${file}:${line}: <${name}> sets ${a[1]} twice`);
      seen.add(a[1]);
    }
    if (close) {
      const open = stack.pop();
      if (open?.name !== name) fail(`${file}:${line}: </${name}> closes <${open?.name}> from line ${open?.line}`);
    } else if (!self) stack.push({ name, line });
  }
  for (const s of stack) fail(`${file}:${s.line}: <${s.name}> is never closed`);
}

// ---------- resource keys ----------
const keysIn = (text) => new Set([...text.matchAll(/x:Key="([^"]+)"/g)].map((m) => m[1]));
const external = new Set();
for (const f of ['Vaporsoft.Theme.xaml', 'Vaporsoft.Tokens.xaml', 'Vaporsoft.Glyphs.xaml']) for (const k of keysIn(read(f))) external.add(k);

// ---------- the controls ----------
const parts = ['Vaporsoft.Base.xaml', 'Vaporsoft.Controls.xaml', 'Vaporsoft.Kit.xaml', 'Vaporsoft.Files.xaml'].map((file) => [file, read(file).replace(/<!--[\s\S]*?-->/g, (c) => c.replace(/[^\n]/g, ' '))]);
const every = new Set([...external, ...parts.flatMap(([, text]) => [...keysIn(text)])]);
for (const [file, text] of parts) {
  wellFormed(text, file);
  for (const m of text.matchAll(/\{(?:StaticResource|ThemeResource)\s+(Vs\.[^}\s]+)\s*\}/g))
    if (!every.has(m[1])) fail(`${file}:${text.slice(0, m.index).split('\n').length}: ${m[1]} is not defined in the winui dictionaries`);
}

// ---------- the controls that are drawn in code ----------
const named = parts.map(([, text]) => text).join('');
for (const name of Object.keys(DRAWN)) if (!named.includes('TargetType="vs:' + name + '"')) fail('Vaporsoft.Kit.xaml: no <Style TargetType="vs:' + name + '"/>, so WinUI does not know the type');

if (errors.length) {
  console.error(errors.join('\n'));
  console.error(`check-winui: ${errors.length} problem(s)`);
  process.exit(1);
}
console.log(`check-winui: the ${parts.length} dictionaries of the controls are well-formed and name only keys that exist`);
