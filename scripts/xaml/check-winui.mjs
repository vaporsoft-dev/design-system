// Checks the WinUI 3 dictionaries without Windows: Base, Controls, Kit and Files are well-formed and name only keys that
// exist, and in the hand-written chrome (platforms/xaml/winui/Vaporsoft.Chrome.xaml):
//   - the XAML is well-formed;
//   - every {StaticResource} and {ThemeResource} key exists in it or in the generated winui dictionaries;
//     StaticResource only names keys defined earlier in the same file (WinUI resolves it while loading, so a key
//     from a sibling merged dictionary would fail); keys from Theme, Tokens and Glyphs go through ThemeResource;
//   - every TemplateBinding in a vs: template names a property of the control (its C# dependency properties or Control's own);
//   - every Setter Target names an element of its template, and vs: properties set there exist;
//   - every title bar template has the visual states VsTitleBar.cs asks for.
// On Windows, scripts/xaml/winuicheck runs the controls and the sample app: npm run check:winui
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const dir = path.join(repo, 'platforms/xaml/winui');
const read = (f) => fs.readFileSync(path.join(dir, f), 'utf8');
const errors = [];
const fail = (m) => errors.push(m);

const chromeFile = 'Vaporsoft.Chrome.xaml';
const source = read(chromeFile);
// Comments hold usage examples; blank them (keeping line numbers) so only real markup is checked below.
const chrome = source.replace(/<!--[\s\S]*?-->/g, (c) => c.replace(/[^\n]/g, ' '));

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
wellFormed(source, chromeFile);

// ---------- resource keys ----------
const keysIn = (text) => new Set([...text.matchAll(/x:Key="([^"]+)"/g)].map((m) => m[1]));
const external = new Set();
for (const f of ['Vaporsoft.Theme.xaml', 'Vaporsoft.Tokens.xaml', 'Vaporsoft.Glyphs.xaml']) for (const k of keysIn(read(f))) external.add(k);

const own = new Map(); // key -> offset where it is defined
for (const m of chrome.matchAll(/x:Key="([^"]+)"/g)) {
  if (own.has(m[1])) fail(`${chromeFile}: ${m[1]} is defined twice`);
  own.set(m[1], m.index);
}
const lineAt = (i) => chrome.slice(0, i).split('\n').length;
for (const m of chrome.matchAll(/\{(StaticResource|ThemeResource)\s+([^}\s]+)\s*\}/g)) {
  const [, kind, key] = m;
  const at = `${chromeFile}:${lineAt(m.index)}`;
  if (kind === 'StaticResource') {
    if (!own.has(key)) fail(`${at}: StaticResource ${key} is not defined in this file${external.has(key) ? ' (use ThemeResource for keys from the generated dictionaries)' : ''}`);
    else if (own.get(key) > m.index) fail(`${at}: StaticResource ${key} is used before it is defined`);
  } else if (!own.has(key) && !external.has(key)) fail(`${at}: ThemeResource ${key} is not defined in the winui dictionaries`);
}

// ---------- C# properties ----------
const csProps = (file) => new Set([...read(file).matchAll(/DependencyProperty (\w+)Property\b/g)].map((m) => m[1]));
const props = { 'vs:VsTitleBar': csProps('VsTitleBar.cs'), 'vs:VsChromeButton': csProps('VsChromeButton.cs') };
const controlProps = ['Background', 'Foreground', 'BorderBrush', 'BorderThickness', 'CornerRadius', 'Padding', 'HorizontalContentAlignment',
  'VerticalContentAlignment', 'Content', 'ContentTemplate', 'FontFamily', 'FontSize', 'FontWeight', 'CharacterSpacing', 'Flyout'];

// ---------- templates ----------
const templates = [...chrome.matchAll(/<ControlTemplate\b([^>]*)>([\s\S]*?)<\/ControlTemplate>/g)].map((m) => ({
  key: /x:Key="([^"]+)"/.exec(m[1])?.[1] ?? '(inline)',
  target: /TargetType="([^"]+)"/.exec(m[1])?.[1],
  body: m[2],
  at: lineAt(m.index),
}));
for (const t of templates) {
  const names = new Set([...t.body.matchAll(/x:Name="([^"]+)"/g)].map((m) => m[1]));
  if (props[t.target]) {
    for (const m of t.body.matchAll(/\{TemplateBinding\s+(\w+)\s*\}/g))
      if (!props[t.target].has(m[1]) && !controlProps.includes(m[1])) fail(`${chromeFile}:${t.at} ${t.key}: TemplateBinding ${m[1]} is not a property of ${t.target}`);
  }
  for (const m of t.body.matchAll(/<Setter Target="([\w]+)\.([\w]+)"/g)) {
    if (!names.has(m[1])) fail(`${chromeFile}:${t.at} ${t.key}: Setter Target ${m[1]} is not an element of the template`);
    const el = new RegExp(`<([\\w:]+)[^>]*x:Name="${m[1]}"`).exec(t.body)?.[1];
    if (props[el] && !props[el].has(m[2]) && !controlProps.includes(m[2]) && !['Visibility', 'Width', 'Height', 'Margin'].includes(m[2]))
      fail(`${chromeFile}:${t.at} ${t.key}: ${el} has no property ${m[2]}`);
  }
}

// Every look template has the states VsTitleBar.cs goes to, and every key part it looks for is a VsChromeButton.
const bar = read('VsTitleBar.cs');
const states = new Set([...bar.matchAll(/"(Active|Inactive|Restored|Maximised|FullScreen|Unpinned|Pinned|Expanded|Collapsed|KeysIdle|KeysHover)"/g)].map((m) => m[1]));
const looks = templates.filter((t) => t.target === 'vs:VsTitleBar');
if (looks.length !== 5) fail(`${chromeFile}: expected five title bar templates, found ${looks.length}`);
for (const t of looks) {
  for (const s of states) if (!t.body.includes(`<VisualState x:Name="${s}"`)) fail(`${chromeFile}:${t.at} ${t.key}: no visual state ${s}`);
  for (const m of t.body.matchAll(/x:Name="(PART_(?:Minimise|Maximise|Close|Pin|FullScreen|Collapse|Back|MainMenu))"/g)) {
    const el = new RegExp(`<([\\w:]+)[^>]*x:Name="${m[1]}"`).exec(t.body)?.[1];
    if (el !== 'vs:VsChromeButton') fail(`${chromeFile}:${t.at} ${t.key}: ${m[1]} must be a vs:VsChromeButton`);
  }
  if (!t.body.includes('x:Name="PART_Close"')) fail(`${chromeFile}:${t.at} ${t.key}: no close key`);
}
for (const k of ['WindowsTemplate', 'MacTemplate', 'GnomeTemplate', 'StudioTemplate', 'ToolTemplate'])
  if (!chrome.includes(`<Setter Property="${k}" Value="{StaticResource Vs.TitleBar.${k}}"/>`)) fail(`${chromeFile}: the default style doesn't set ${k}`);

// ---------- the controls ----------
const parts = ['Vaporsoft.Base.xaml', 'Vaporsoft.Controls.xaml', 'Vaporsoft.Kit.xaml', 'Vaporsoft.Files.xaml'].map((file) => [file, read(file).replace(/<!--[\s\S]*?-->/g, (c) => c.replace(/[^\n]/g, ' '))]);
const every = new Set([...external, ...own.keys(), ...parts.flatMap(([, text]) => [...keysIn(text)])]);
for (const [file, text] of parts) {
  wellFormed(text, file);
  for (const m of text.matchAll(/\{(?:StaticResource|ThemeResource)\s+(Vs\.[^}\s]+)\s*\}/g))
    if (!every.has(m[1])) fail(`${file}:${text.slice(0, m.index).split('\n').length}: ${m[1]} is not defined in the winui dictionaries`);
}

if (errors.length) {
  console.error(errors.join('\n'));
  console.error(`check-winui: ${errors.length} problem(s)`);
  process.exit(1);
}
console.log(`check-winui: ${chromeFile} is well-formed; ${own.size} keys, ${templates.length} templates, every resource key and template binding resolves; the ${parts.length} dictionaries of the controls name only keys that exist`);
