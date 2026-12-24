// Writes what an AI agent (or anyone in a hurry) reads to build with the system:
//   agent/llms.txt    the short guide, from agent/guide.md, with the lists filled in
//   agent/index.json  every component of every platform, one per line, and the icons with search words
// Both are made from the sources the packages are made from, so they can't differ:
// scripts/xaml/kit.mjs for Avalonia, components/<Name>/ for the web and icons/.
// They ship in the npm and NuGet packages and with Storybook.
import { readFileSync, writeFileSync, existsSync, mkdirSync, cpSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { gzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { CONTROLS, PLATFORM_CONTROLS } from './xaml/kit.mjs';
import { dialect } from './xaml/dialect.mjs';
import { variants } from './variants.mjs';
import { partsFor, usedClasses } from '../agent/check.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const read = (f) => readFileSync(join(root, f), 'utf8');
const json = (f) => JSON.parse(read(f));
const { version } = json('package.json');

// ---------- Avalonia ----------
const property = ([type, value, text, mode]) => {
  const p = { type: Array.isArray(type) ? type.join(' | ') : type === 'slot' ? 'object' : type };
  if (value !== null && value !== undefined) p.default = value;
  if (mode) p.mode = mode;
  return { ...p, text };
};
const avalonia = [
  ...Object.entries(CONTROLS).map(([name, c]) => ({
    name, tag: `vs:${name}`, summary: c.summary, use: c.use, not: c.not, inherits: c.base,
    ...(c.content && { content: c.content }),
    properties: Object.fromEntries(Object.entries(c.props || {}).map(([k, v]) => [k, property(v)])),
    ...(c.events && { events: c.events }), example: c.example,
  })),
  ...Object.entries(PLATFORM_CONTROLS).map(([name, c]) => ({
    name, tag: name, summary: c.summary, use: c.use, not: c.not,
    ...(c.classes && { classes: typeof c.classes === 'string' ? PLATFORM_CONTROLS[c.classes].classes : c.classes }),
    ...(c.props && { properties: Object.fromEntries(Object.entries(c.props).map(([k, text]) => [k, { text }])) }),
    example: c.example,
  })),
];

// ---------- web ----------
const plainText = (md) => md.replace(/\*\*/g, '').replace(/\s+/g, ' ').trim();
// The rows of every table with a Class column: what the class is, or does.
function classesOf(readme) {
  const out = {};
  for (const [table] of readme.matchAll(/^\|.*\|\n\|[ -|]*\|\n(?:\|.*\|\n?)+/gm)) {
    const rows = table.trim().split('\n').map((l) => l.slice(1, -1).split(/(?<!\\)\|/).map((c) => c.trim()));
    const at = rows[0].findIndex((h) => /^class(es)?$/i.test(h));
    if (at < 0) continue;
    for (const row of rows.slice(2)) if (row[at]?.includes('`')) out[row[at].replace(/`/g, '')] ||= plainText(row.filter((_, i) => i !== at).join('; '));
  }
  return out;
}
// The Avalonia controls that do what a web component does.
const avaloniaFor = (name) => [[CONTROLS, 'vs:'], [PLATFORM_CONTROLS, '']].flatMap(([set, prefix]) =>
  Object.entries(set).filter(([, c]) => [c.web].flat().includes(name)).map(([n]) => prefix + n));
const components = json('components/index.json').components.filter((c) => c.snippet);
const web = components.map((c) => {
  const readme = read(c.readme);
  const [, use] = readme.match(/^- \*\*Use it for\*\* (.*)$/m) || [];
  const [, not] = readme.match(/^- \*\*Not for\*\* (.*)$/m) || [];
  const classes = classesOf(readme);
  // The class attributes in the preview, by the caption they stand under.
  const shown = Object.fromEntries(Object.entries(variants(read(c.snippet), read(c.preview)).shown).map(([k, v]) => [k, v.slice(0, 8)]).filter(([, v]) => v.length > 1 || v[0].includes(' ')));
  const icons = /^(Glyphs|FileIcons)/.test(c.name);
  const control = avaloniaFor(c.name);
  return {
    name: c.name, group: c.title.split('/').slice(0, -1).join(' / ').replace(/^\d+ /, ''), summary: c.subtitle,
    ...(use && { use: `For ${use}`, not: `For ${not}` }), ...(icons && { use: 'See the icons at the end of this file.' }),
    css: partsFor(usedClasses(read(c.snippet))).map((f) => `css/parts/${f}`), ...(Object.keys(classes).length && { classes }), ...(!icons && Object.keys(shown).length && { variants: shown }),
    ...(!icons && { html: read(c.snippet).trim() }), readme: c.readme,
    avalonia: control.length ? control.join(', ') : c.xaml?.avalonia && !icons ? `agent/snippets/${c.name}.axaml` : undefined,
  };
});
const silent = web.filter((c) => !c.use).map((c) => c.name);
if (silent.length) throw new Error(`These components do not say when to use them ("- **Use it for** …" and "- **Not for** …; use …" in the README): ${silent.join(', ')}`);

// ---------- icons ----------
const PREFIX = { Glyphs: '', 'File icons': 'file/', Folders: 'folder/', Places: 'place/', Apps: 'app/' };
const manifest = json('icons/manifest.json').icons.map((i) => ({ ...i, name: PREFIX[i.set] + i.name.replace(/^\./, '') }));
const words = {};
for (const [word, names] of Object.entries(json('icons/words.json'))) for (const n of names.split(' ')) (words[n] ||= []).push(word);
const glyphs = manifest.filter((i) => i.set === 'Glyphs');
const icons = Object.fromEntries(manifest.map((i) => [i.name, [i.group.toLowerCase(), ...(words[i.name] || [])].join(', ')]));

// ---------- WPF and WinUI 3 ----------
const styles = [...read('platforms/xaml/wpf/Vaporsoft.Controls.xaml').matchAll(/x:Key="(Vs\.(?:Button|CheckBox|RadioButton|Switch|TextBox|TextArea|ComboBox|Slider)[\w.-]*)" TargetType="(\w+)"/g)].map(([, k]) => k);
// The vs: controls are the same as in Avalonia; only what stands around them is written differently.
const examples = (platform, without = []) => Object.fromEntries(Object.entries(CONTROLS).filter(([name]) => !without.includes(name)).map(([name, c]) => [`vs:${name}`, dialect(platform, c.example)]));
const wpf = { examples: examples('wpf'), styles, snippets: Object.fromEntries(components.filter((c) => c.xaml?.wpf).map((c) => [c.name, `agent/snippets/${c.name}.xaml`])) };
const winuiStyles = ['Controls', 'Base'].flatMap((f) => [...read(`platforms/xaml/winui/Vaporsoft.${f}.xaml`).matchAll(/<Style x:Key="(Vs\.[\w.-]+)"/g)].map(([, k]) => k));
const winui = { examples: examples('winui'), styles: winuiStyles };

// ---------- write ----------
const lines = (items) => items.map((i) => JSON.stringify(i)).join(',\n');
const recipe = (name, text, page) => ({ name, text, avalonia: `agent/recipes/avalonia/${page}.axaml`, wpf: `agent/recipes/wpf/${page}.xaml`, winui: `agent/recipes/winui/${page}.xaml`, web: `agent/recipes/web/${name}.html` });
const recipes = [
  recipe('settings', 'A settings page: groups of rows, switches, choices, a row that opens.', 'SettingsPage'),
  recipe('list-details', 'A list with a search field, and the details of the selected row beside it.', 'ListDetailsPage'),
  recipe('editor', 'A small picture to draw on, with a toolbar and a question before it is cleared.', 'EditorPage'),
  recipe('dashboard', 'Live numbers, a chart and meters.', 'DashboardPage'),
  recipe('sign-in', 'A form with labels, an error and one primary button.', 'SignInPage'),
  recipe('states', 'Empty, nothing found, loading and error.', 'StatesPage'),
];
for (const r of recipes) for (const f of [r.avalonia, r.wpf, r.winui, r.web]) if (!existsSync(join(root, f))) throw new Error(`The recipe ${f} is missing`);
const out = `{
"name": "Vaporsoft design system", "version": "${version}",
"about": "One component per line. avalonia: controls for Avalonia, properties with type, default and allowed values. wpf: the vs: controls have the same names and properties there; its examples, styles and snippets. winui: the same for WinUI 3, without snippets. web: HTML to copy, the stylesheets it needs and its classes. icons: name, then its group and words to search by.",
"recipes": ${JSON.stringify(recipes)},
"avalonia": [
${lines(avalonia)}
],
"wpf": ${JSON.stringify(wpf)},
"winui": ${JSON.stringify(winui)},
"web": [
${lines(web)}
],
"icons": {
${Object.entries(icons).map(([k, v]) => `${JSON.stringify(k)}: ${JSON.stringify(v)}`).join(',\n')}
}
}
`;
JSON.parse(out);
mkdirSync(join(root, 'agent'), { recursive: true });
writeFileSync(join(root, 'agent/index.json'), out);

const kb = (n) => `${Math.round(n / 1024)} KB`;
const everything = readFileSync(join(root, 'css/vaporsoft.min.css'));
const lower = (s) => s[0].toLowerCase() + s.slice(1);
const groupsOf = (items, key) => Object.entries(Object.groupBy(items, key));
const tokens = json('tokens/tokens.json');
const names = tokens.color.tokens.map((t) => t.name).filter((n) => !/^(carmine-\d+|chart|brand)/.test(n));
const pascal = (n) => n.replace(/(^|-)(\w)/g, (m, d, c) => c.toUpperCase());
const fill = {
  version,
  cssAll: `${kb(everything.length)}, ${kb(gzipSync(everything).length)} compressed`,
  brushes: names.map((n) => `\`${pascal(n)}\``).join(', '),
  avalonia: avalonia.map((c) => `- \`${c.tag}\`: ${lower(c.summary)} ${c.use}`).join('\n'),
  wpf: '`Style="{StaticResource Vs.Button.Primary}"`, also `Ghost`, `Outline`, `Ink`, `Danger`, `DangerQuiet`, each with `.Small`, `.Large` and `.Icon`; `Vs.Switch` for a CheckBox and `Vs.TextArea` for a TextBox',
  web: groupsOf(web.filter((c) => c.html), (c) => c.group.split(' / ')[0]).map(([g, list]) => `**${g}**\n${list.map((c) => `- ${c.name}: ${c.use.replace(/^For /, '')}`).join('\n')}`).join('\n\n'),
  iconCount: String(manifest.length),
  icons: groupsOf(glyphs, (i) => i.group).map(([g, list]) => `- ${g}: ${list.map((i) => i.name).join(' ')}`).join('\n'),
  otherIcons: manifest.filter((i) => /^(folder|place)\//.test(i.name)).map((i) => i.name).join(' '),
};
const guide = read('agent/guide.md').replace(/\{\{(\w+)\}\}/g, (all, k) => { if (!(k in fill)) throw new Error(`agent/guide.md: nothing to fill ${all} with`); return fill[k]; });
writeFileSync(join(root, 'agent/llms.txt'), guide);

// The projects of the recipes ask for this version of the package.
for (const sample of ['agent/recipes/avalonia/Sample.csproj', 'agent/recipes/wpf/Sample.csproj', 'agent/recipes/winui/Sample.csproj'])
  writeFileSync(join(root, sample), read(sample).replace(/(Include="Vaporsoft\.DesignSystem\.\w+" Version=")[^"]*/, `$1${version}`));

// Storybook serves them at /llms.txt and /agent/.
const site = join(root, 'build/site');
mkdirSync(join(site, 'agent'), { recursive: true });
writeFileSync(join(site, 'llms.txt'), guide);
for (const f of ['index.json', 'llms.txt', 'recipes']) if (existsSync(join(root, 'agent', f))) cpSync(join(root, 'agent', f), join(site, 'agent', f), { recursive: true });
console.log(`agent: ${avalonia.length} Avalonia controls, ${web.length} web components, ${manifest.length} icons; guide ${(guide.length / 1024).toFixed(0)} KB, index ${(out.length / 1024).toFixed(0)} KB`);
