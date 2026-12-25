// Finds a chrome or a part that is missing somewhere: in the lists beside this file (and so in the window explorer and
// on the pages), in the CSS, or in the controls for Avalonia, WPF and WinUI 3. And draws every part in every chrome.
// Used by scripts/check.mjs; returns a list of problems. In a browser scripts/partscheck.js uses the explorer itself.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { CONTROLS, ENUMS } from '../xaml/kit.mjs';
import { CHROMES, STATES, win, xaml } from './chromes.js';
import { GROUPS, KEYS, PARTS, useGlyphs } from './parts.js';
import { APPS } from './samples.js';

// Bars and pieces that are no chrome and no part: they stand on the page of AppWindow, or are hooks for an app.
const OTHER = 'vc--dlg vc--term vc--web vc-kj vc-seal vc-tab vc-tabs vc-add vc-nodrag vw--dlg vw--shell vw--term vw-addr vw-url vw-url-k vw-dlg-b vw-dlg-f vwg vwg-2 vwg-s vwg-k vwg-kj vwg-nm vwg-nt'.split(' ');

export function windowProblems(root) {
  const problems = [], say = (what) => problems.push(`scripts/windows: ${what}`);
  const read = (file) => readFileSync(join(root, file), 'utf8'), glyphs = JSON.parse(read('scripts/windows/glyphs.json'));
  useGlyphs((name) => { if (!(name in glyphs)) { say(`glyphs.json has no ${name}: run npm run windows`); return ''; } return glyphs[name]; });
  const names = Object.keys(PARTS), css = ['css/src/20-chrome.css', 'css/src/70-chrome.css'].map(read).join('').replace(/\/\*[\s\S]*?\*\//g, '');

  // ---------- every part, in every chrome, with every app ----------
  // A mark is one simple selector: a class, an attribute, or both.
  const marks = (html, mark) => [...html.matchAll(/<\w[^>]*>/g)].some(([tag]) => [...mark.matchAll(/\.([\w-]+)|\[([\w-]+)(\^?=)?"?([\w ]+)?"?\]/g)].every(([, cls, name, how, value]) => {
    if (cls) return new RegExp(`\\sclass="[^"]*(?<![\\w-])${cls}(?![\\w-])`).test(tag);
    const has = new RegExp(`\\s${name}(?:="([^"]*)")?(?=[\\s>])`).exec(tag);
    return has && (!how || (how === '=' ? has[1] === value : has[1]?.startsWith(value)));
  }));
  const drawn = [];
  for (const [chrome, own] of Object.entries(CHROMES)) {
    for (const part of own.shows) if (!PARTS[part]) say(`${chrome} shows the part ${part}, which is not in parts.js`);
    drawn.push(win(chrome, names, APPS.nfty, { settings: Object.keys(own.settings) }));
    for (const app of Object.values(APPS)) {
      const all = win(chrome, names, app, { edges: 'on' });
      drawn.push(all, win(chrome, [], app));
      for (const wrong of all.match(/undefined|NaN|\[object|<!--/g) || []) say(`${chrome} with ${app.name} writes "${wrong}"`);
      for (const part of names) {
        for (const [html, when] of [[all, 'among all parts'], [win(chrome, [part], app), 'alone'], [win(chrome, [part, 'foot'], app), 'with the status']]) if (!marks(html, PARTS[part].mark)) say(`${chrome} does not draw ${part} ${when}: nothing matches ${PARTS[part].mark}`);
        if (marks(win(chrome, [], app), PARTS[part].mark)) say(`${chrome} draws ${part} (${PARTS[part].mark}) when it is off`);
        const once = [...all.matchAll(/<\w[^>]*>/g)].filter(([tag]) => marks(tag, PARTS[part].mark)).length;
        if (once > 1) say(`${chrome} draws ${part} ${once} times`);
      }
    }
    // The same parts again, in the opposite order: a chrome decides where they stand.
    if (win(chrome, [...names].reverse(), APPS.nfty) !== win(chrome, names, APPS.nfty)) say(`${chrome} puts its parts in the order in which they were asked for`);
  }
  for (const [name, part] of Object.entries(PARTS)) {
    if (!GROUPS[part.group]) say(`${name} is in the group ${part.group}, which is not in GROUPS`);
    if (part.key && !KEYS.includes(name)) say(`${name} is a key of the window and not in KEYS`);
  }

  // ---------- the CSS ----------
  const classes = new Set([...css.matchAll(/\.(v[cw][\w-]*)/g)].map((m) => m[1])), used = new Set(drawn.flatMap((html) => [...html.matchAll(/class="([^"]*)"/g)].flatMap((m) => m[1].split(' '))));
  for (const cls of classes) if (!used.has(cls) && !OTHER.includes(cls)) say(`the CSS has .${cls}, which no chrome or part here draws`);
  for (const chrome of Object.keys(CHROMES)) for (const cls of [`vw--${chrome}`, `vc--${chrome}`]) if (!classes.has(cls)) say(`the CSS has no .${cls}`);
  for (const state of Object.keys(STATES)) if (!new RegExp(`\\.${state}(?![\\w-])`).test(css)) say(`the CSS has no .${state}`);

  // ---------- Avalonia, WPF and WinUI 3 ----------
  const looks = Object.entries(ENUMS).find(([, [name]]) => name === 'WindowLook')[0].split(',').filter((l) => l !== 'System'), here = Object.values(CHROMES).map((c) => c.name);
  for (const look of looks) if (!here.includes(look)) say(`the apps have the chrome ${look}, which is not in chromes.js`);
  for (const name of here) if (!looks.includes(name)) say(`${name} is no WindowLook in scripts/xaml/kit.mjs`);
  const app = APPS.akira, code = Object.keys(CHROMES).map((c) => xaml(c, names, app, { settings: Object.keys(CHROMES[c].settings) })).join('');
  const controls = new Set([...code.matchAll(/<vs:(\w+)[\s/>]/g)].map((m) => m[1]));
  for (const name of controls) if (!CONTROLS[name]) say(`parts.js writes vs:${name}, which is no control in scripts/xaml/kit.mjs`);
  for (const [, attrs] of code.matchAll(/<vs:AppWindow ([^>]*)>/g)) for (const [, prop] of attrs.matchAll(/(\w+)="/g)) if (prop !== 'Title' && !CONTROLS.AppWindow.props[prop]) say(`an AppWindow is written with ${prop}, which it has not`);
  // ChromeGroup is what PathBar, ViewSwitcher and ChromeTabs are made of.
  for (const [name, c] of Object.entries(CONTROLS)) if (c.web === 'ChromeParts' && !controls.has(name) && name !== 'ChromeGroup') say(`the apps have the part vs:${name}, which no part in parts.js writes`);
  for (const [name, part] of Object.entries(PARTS)) if (part.prop && !CONTROLS.AppWindow.props[part.prop[0]]) say(`${name} sets ${part.prop[0]}, which AppWindow has not`);
  return problems;
}
