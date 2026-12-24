// Checks the hand-written WPF looks (Vaporsoft.Chrome.xaml and Vaporsoft.Files.xaml) for what the WPF build
// can't see on Linux, where WPF doesn't run: every StaticResource is defined earlier in the file, every
// DynamicResource exists in the file, in both colour sets, the tokens or the controls, every TargetName names an
// element of its own template, and every vs:VsChrome member and vs: class it uses exists in the C# files.
// Used by scripts/check.mjs; returns a list of problems.
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

export function wpfChromeProblems(root) {
  const dir = join(root, 'platforms/xaml/wpf');
  const read = (f) => readFileSync(join(dir, f), 'utf8');
  const cs = [dir, join(dir, '../shared'), join(dir, '../windows')].flatMap((d) => readdirSync(d).filter((f) => f.endsWith('.cs')).map((f) => readFileSync(join(d, f), 'utf8'))).join('\n');
  return ['Vaporsoft.Chrome.xaml', 'Vaporsoft.Files.xaml'].flatMap((file) => problemsOf(file, read, cs));
}

function problemsOf(file, read, cs) {
  const xaml = read(file).replace(/<!--[\s\S]*?-->/g, (c) => ' '.repeat(c.length));
  const keysIn = (text) => new Set([...text.matchAll(/x:Key="([^"]+)"/g)].map((m) => m[1]));
  const light = keysIn(read('Vaporsoft.Colors.Light.xaml'));
  const dark = keysIn(read('Vaporsoft.Colors.Dark.xaml'));
  const shared = keysIn(read('Vaporsoft.Tokens.xaml') + read('Vaporsoft.Controls.xaml'));
  const own = keysIn(xaml);
  const line = (i) => xaml.slice(0, i).split('\n').length;
  const problems = [];
  const say = (i, what) => problems.push(`platforms/xaml/wpf/${file}:${line(i)} ${what}`);

  const firstKey = new Map();
  for (const m of xaml.matchAll(/x:Key="([^"]+)"/g)) if (!firstKey.has(m[1])) firstKey.set(m[1], m.index);
  for (const m of xaml.matchAll(/\{StaticResource ([^}\s]+)\}/g)) {
    const at = firstKey.get(m[1]);
    if (at === undefined) say(m.index, `StaticResource ${m[1]} is not defined in this file`);
    else if (at > m.index) say(m.index, `StaticResource ${m[1]} is used before it is defined`);
  }
  for (const m of xaml.matchAll(/\{DynamicResource ([^}\s]+)\}/g)) {
    const k = m[1];
    if (!own.has(k) && !shared.has(k) && !(light.has(k) && dark.has(k))) say(m.index, `DynamicResource ${k} exists in neither this file, the tokens, the controls nor both colour sets`);
  }
  for (const t of xaml.matchAll(/<ControlTemplate\b[\s\S]*?<\/ControlTemplate>/g)) {
    const names = new Set([...t[0].matchAll(/x:Name="([^"]+)"/g)].map((m) => m[1]));
    for (const m of t[0].matchAll(/(?:TargetName|SourceName)="([^"]+)"/g))
      if (!names.has(m[1])) say(t.index + m.index, `TargetName ${m[1]} is not an element of this template`);
  }
  const attached = new Set([...cs.matchAll(/RegisterAttached\(\s*"(\w+)"|DependencyProperty \w+Property = Of<\w+>\("(\w+)"/g)].map((m) => m[1] ?? m[2]));
  for (const m of xaml.matchAll(/vs:VsChrome\.(\w+)/g)) {
    const n = m[1];
    const isStatic = /x:Static\s+$/.test(xaml.slice(Math.max(0, m.index - 10), m.index));
    if (isStatic ? !new RegExp(`public static readonly \\w+ ${n}\\b`).test(cs) : !attached.has(n)) say(m.index, `VsChrome.${n} is in no C# file`);
  }
  for (const m of xaml.matchAll(/<vs:(\w+)\b/g))
    if (!new RegExp(`public (static |sealed )?(partial )?class ${m[1]}\\b`).test(cs)) say(m.index, `class ${m[1]} is in no C# file`);
  return problems;
}
