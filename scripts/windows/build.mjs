// Writes the pages of AppWindow, WindowChrome and ChromeParts and the title bars of the page examples from the chromes
// and parts beside this file, and the drawings that the window explorer needs. Run by: npm run generate
import { globSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { CHROMES, STATES, bar, win } from './chromes.js';
import { GROUPS, PARTS, button, cap, g12, icon, key, more, seal, useGlyphs, withDefaults } from './parts.js';
import { APPS, stat } from './samples.js';
import { formatHtml } from '../format-html.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const used = {};
useGlyphs((name) => used[name] ??= (() => {
  const [file] = globSync(`icons/glyphs/current/*/${name}-16.svg`, { cwd: root });
  if (!file) throw new Error(`scripts/windows: there is no glyph ${name}`);
  return /<svg[^>]*>([\s\S]*)<\/svg>/.exec(readFileSync(join(root, file), 'utf8'))[1];
})());

const label = (n, kanji, name, note) => `<div class="vwg-k"><b>${String(n).padStart(2, '0')}</b><span class="vwg-kj" lang="ja">${kanji}</span><span class="vwg-nm">${name}</span><span class="vwg-nt">${note}</span></div>`;
const app = APPS.nfty, kinds = Object.keys(CHROMES), listed = (names) => `${names.slice(0, -1).join(', ')} and ${names.at(-1)}`;
/** A chrome with its own parts, around the same app. */
const sample = (chrome, { parts = CHROMES[chrome].shows, height = 520, attrs = '', ...rest } = {}) => win(chrome, parts, app, { attrs: `${attrs} style="height:${height}px"`, ...rest });
const SMALL = { cls: 'is-small', attrs: ' data-vw-small' };

function write(name, subtitle, body, height, head) {
  const file = join(root, 'components', name, 'preview.html');
  let old = ''; // keep the chapter head the page has
  try { old = /<div class="ch9">[\s\S]*?<!--\/ch9-->/.exec(readFileSync(file, 'utf8'))[0].replace(/<p class="ch9-s">[\s\S]*?<\/p>/, () => `<p class="ch9-s">${subtitle}</p>`); } catch { old = head(subtitle); }
  writeFileSync(file, `<!-- @dsCard group="Windows and surfaces" height=${height} subtitle="${subtitle}" -->\n<div class="dual one st"><div data-theme="">${old}${body}</div></div>\n`);
}

// ---------- AppWindow: each design as a working app ----------

{
  const out = [];
  const next = (kanji, name, note, body) => out.push(label(out.length + 1, kanji, name, note) + body);
  for (const c of kinds) { const { name, system, kanji, note } = CHROMES[c]; next(kanji, `${name} · ${system}`, note, sample(c)); }
  next('小', 'Small', 'The form of each below 560 px, and for a tool window', `<div class="vwg-s">${kinds.map((c) => sample(c, { ...SMALL, height: 480 })).join('')}</div>`);
  next('問', 'Dialog', 'Close only, kanji mark, carmine rule on the leading edge', `<div class="vw vw--dlg"><header class="vc vc--dlg"><span class="vc-kj" lang="ja" aria-hidden="true">消</span><span class="vc-t">Delete 3 exports?</span><div class="vc-ctl">${cap('close')}</div></header>` +
    '<div class="vw-body" style="display:block"><p class="vw-dlg-b" style="margin:0">loom-4k.png and 2 more will be removed from this computer. You can\'t undo this.</p><div class="vw-dlg-f"><a class="btn sm">Cancel</a><a class="btn sm d">Delete 3 files</a></div></div></div>');
  const own = `<div class="vc-ctl">${['min', 'max', 'close'].map((k) => cap(k)).join('')}</div>`;
  next('端', 'Terminal', 'Kata CLI · the tab strip is the title bar, carmine marks the live shell',
    `<div class="vw vw--term"><header class="vc vc--term"><nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true"><span class="p">&gt;_</span>pwsh · kata</button><button class="vc-tab" role="tab" aria-selected="false"><span class="p">$</span>bash · studio-mac</button></nav><button class="vc-add" aria-label="New tab">${g12('plus')}</button>${own}</header>` +
    '<div class="vw-body" style="display:block"><pre><span class="p">PS&gt;</span> akira sensors --group cpu,gpu\n<span class="m"># 2 groups · 1 Hz · ETW</span>\ncpu.package.temp   61.5 °C\ngpu.core.temp      54.0 °C\n<span class="ok">✓ loom online</span>\n<span class="p">PS&gt;</span> <span class="cur"></span></pre></div></div>');
  next('網', 'Browser', 'vaporsoft.dev · square tabs over an address bar, the active tab joins the page',
    `<div class="vw "><header class="vc vc--web"><nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true">${seal('彰')}Vaporsoft · Akira</button><button class="vc-tab" role="tab" aria-selected="false">${seal('彩')}NFTY releases</button></nav>${own}</header>` +
    `<div class="vw-addr">${key('chevron-left', 'Back')}${key('chevron-right', 'Forward')}${key('refresh', 'Reload')}<span class="vw-url">${icon('lock')}<b>vaporsoft.dev</b>/akira<span class="vw-url-k" lang="ja">彰</span></span></div>` +
    `<div class="vw-body"><div class="vb-main"><div class="vb-hd"><h3>Akira</h3><span>Hardware fabric, 1.4.1</span></div><div class="vb-stats">${stat('Snapshot types', '26', '', 100)}${stat('Providers', '1', '', 33)}${stat('Surfaces', '2', '', 66)}${stat('Licence', 'MIT', '', 100)}</div></div></div></div>`);
  next('静', 'Not in use', 'Click a window to bring it forward: the others go grey', `<div class="vwg" style="gap:12px">${kinds.map((c, i) => sample(c, { cls: `${i ? 'un ' : ''}is-min` })).join('')}</div>`);
  const row = (c) => {
    const acts = { bench: ['close'], chamber: ['close', 'min', 'max'], rack: ['close', 'min', 'max'] }[c] || ['pin', 'min', 'max', 'close'], shape = { bench: ' sv-box', chamber: ' sv-dot' }[c] || '', hot = c === 'bench' ? 'close' : 'max';
    const cell = (states = {}, un = '') => `<div class="vw${un}"><div class="vc vc--${c}"><div class="vc-ctl${shape}">${acts.map((k) => cap(k, { cls: states[k] })).join('')}</div></div></div>`;
    return `<div class="lbl">${CHROMES[c].name}</div>${cell()}${cell({ [hot]: 'is-hover' })}${cell({ [hot]: 'is-press' })}${cell({ close: 'is-hover' })}${cell({}, ' un')}`;
  };
  next('態', 'Window keys', 'One set in three shapes: flat, boxed and small squares. Each is a real button', `<div class="wc-scroll"><div class="vst"><div>Window</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Close hover</div><div>Not in use</div>${kinds.map(row).join('')}</div></div>`);
  write('AppWindow', `Seven windows around the same app: ${listed(kinds.map((c) => CHROMES[c].name))}, with their small forms, a dialog, a terminal and a browser`, `<div class="vwg">${out.map((o) => `<section>${o}</section>`).join('')}</div>`, 7600);
}

// ---------- the title bars of the page examples ----------

for (const [name, chrome, who, given] of [['AppShell', 'tray', app, { sub: 'Library' }], ['SettingsScreen', 'tray', app, { sub: 'Settings' }], ['KataConsole', 'section', APPS.kata, { id: true }], ['NftyExport', 'tray', app, { sub: 'Wallpapers' }]]) {
  const file = join(root, 'components', name, 'preview.html'), html = readFileSync(file, 'utf8'), old = /<header class="vc vc--in[\s\S]*?<\/header>/;
  if (!old.test(html)) throw new Error(`${name}: no title bar found`);
  writeFileSync(file, html.replace(old, () => bar(chrome, who, given).replace('<header class="vc', '<header class="vc vc--in')));
}

// ---------- WindowChrome: the chromes for a window of your own ----------

const pane = (inner) => `<p class="wc-p">${inner}</p>`;
const caption = (name, note) => `<p class="wc-cap"><b>${name}</b>${note}</p>`;
const sections = () => { const out = []; return { out, add: (kanji, name, note, body) => out.push(`<section>${label(out.length + 1, kanji, name, note)}${body}</section>`) }; };
const themed = (kit) => `<div class="wc-themes">${['light', 'dark'].map((t) => `<div class="wc-th" data-theme="${t}"><span class="wc-th-l">${t}</span><div class="vwg">${kit}</div></div>`).join('')}</div>`;

{
  const { out, add } = sections();
  add('型', 'The windows', 'Seven, each around the same app with the same parts. Pick one for the whole app', '<div class="wc-stack">' + kinds.map((c) => `<div>${caption(`${CHROMES[c].name} · ${CHROMES[c].system}`, CHROMES[c].about)}${sample(c)}</div>`).join('') + '</div>');

  const anatomy = [['vw vw--tray', 'Frame, closed on all sides, with the class of its window'], ['vc vc--tray', 'Title bar: .vc-drag fills the free space you grab'], ['vc-nm · vc-app', 'The name of the app, or the app menu'],
    ['vc-more', "Takes what doesn't fit, by the width of the window"], ['vc-ctl · vc-b', 'Window keys: snap, pin, full screen, collapse, minimise, maximise, close'], ['vw-side', 'Side panel, with data-vw-side'],
    ['vw-page · vw-body', 'The page and what stands on it, and your own page'], ['vw-tabs · vw-row', 'Rows of the page'], ['sbar', 'The StatusBar'], ['vw-edges · vw-grip', 'Resize edges (shown hatched here) and corner grip']];
  add('体', 'Anatomy', 'A window only places components. What you can put in it is in Chrome Parts', win('tray', ['app', 'menu', 'find', 'panel', 'snap', 'pin', 'full', 'pages', 'files', 'nav', 'path', 'foot', 'grip'], app, {
    edges: 'show', body: `<dl class="wc-parts">${anatomy.map(([c, d], i) => `<dt><b>${String(i + 1).padStart(2, '0')}</b><code>.${c}</code></dt><dd>${d}</dd>`).join('')}</dl>`,
  }));

  const keys = [['Minimise', 'min', 'min'], ['Maximise', 'max', 'max'], ['Restore', 'max', 'restore'], ['Full screen', 'full', 'full'], ['Exit full screen', 'full', 'unfull'],
    ['Keep on top', 'pin', 'pin'], ['Collapse', 'fold', 'fold'], ['Expand', 'fold', 'unfold'], ['Snap layouts', 'snap', 'snap'], ['Close', 'close', 'close']];
  const one = (name, act, glyph, cls = '', attrs = '') => `<div><div class="vc vc--tray"><div class="vc-ctl">${button(`vc-b${cls ? ` ${cls}` : ''}`, g12(glyph), name, `data-act="${act}"${attrs ? ` ${attrs}` : ''}`)}</div></div></div>`;
  add('鍵', 'Window keys', 'Square cells, bare 12 px glyphs. Close turns carmine; a pinned key shows carmine at rest', '<div class="wc-scroll"><div class="vst wc-keys"><div>Key</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Focus</div><div>Disabled</div>' +
    keys.map(([n, act, g]) => `<div class="lbl">${n}<code>${act}</code></div>${one(n, act, g, '', act === 'pin' ? 'aria-pressed="true"' : '')}${['is-hover', 'is-press', 'is-focus'].map((s) => one(n, act, g, s)).join('')}${one(n, act, g, '', 'disabled')}`).join('') + '</div></div>');

  const states = { '': ['In use', 'Its name and its marks in carmine'], ...STATES };
  add('態', 'Frame states', 'Classes on .vw. A host reports its real state with a vs:window-state event, which sets them', '<div class="wc-tiles">' + Object.entries(states).map(([cls, [n, d]]) =>
    `<div>${caption(n, d)}${win('tray', ['full', 'pages', 'grip'], app, { body: pane('Window body'), cls, attrs: `${cls === 'is-small' ? ' data-vw-small' : ' data-vw-small="off"'}${cls === 'is-min' ? '' : ' style="height:220px"'}`, edges: 'on' })}</div>`).join('') + '</div>');

  const many = ['app', 'nav', 'path', 'menu', 'find', 'loom', 'lock', 'wins', 'alerts', 'acct', 'pin', 'full'];
  add('幅', 'Narrow windows', "The same bar at three widths. What doesn't fit moves into the More key, by the width of the window",
    `<div class="wc-stack">${['l', 'm', 's'].map((s) => `<div class="wc-w wc-w--${s}">${win('bench', many, app, { cls: 'is-min' })}</div>`).join('')}</div>`);
  add('動', 'Move and resize, live', 'data-vw-drag moves a window by its bar, data-vw-resize lets its edges and grip resize it. Click a window to bring it forward', '<div class="wc-desk">' +
    win('tray', ['snap', 'pin', 'pages', 'grip'], app, { cls: 'wc-w1', attrs: ' data-vw-drag data-vw-resize', edges: 'on', body: pane('Drag this bar. Double-click it to maximise. Pull any edge or the grip. Snap it to a side. Tab to a key and press it.') }) +
    win('slide', ['fold', 'loom'], app, { cls: 'un wc-w2', attrs: ' data-vw-drag data-vw-resize data-vw-small', edges: 'on', body: pane('A tool window: collapse folds it to its bar.') }) + '</div>');
  add('殻', 'Shell window', '.vw--shell: the frame is the whole window of an Electron, Tauri or WebView2 app', '<div class="wc-host"><span class="wc-host-l">Host window · 100% of the viewport</span>' +
    win('rack', ['menu', 'pages', 'files', 'alerts', 'foot'], app, { cls: 'vw--shell', edges: 'show', body: pane('The bar is the OS drag region (app-region: drag); its keys, menus and fields are not. Edges sit just inside the window.') }) + '</div>');
  write('WindowChrome', `Seven windows for an app of your own: ${listed(kinds.map((c) => CHROMES[c].name))}, with every window state`, themed(out.join('')), 11800);
}

// ---------- ChromeParts: each part, in each of its forms ----------

{
  const { out, add } = sections();
  // Which windows show a part in which form: what they write when it is their only part.
  const marked = (html) => html.replace(/ (data-open|aria-current|class="vc-mw vc-fly)[^>]*/g, '');
  const forms = (name) => {
    const p = PARTS[name], found = (p.forms || ['']).map((as) => [as, kinds.filter((c) => marked(win(c, [name], app)).includes(marked(p.draw(app, withDefaults(name), as)))).map((c) => CHROMES[c].name)]);
    return found.map(([as, at]) => [as, at.length === kinds.length ? 'Every window' : at.join(', ')]);
  };
  const cell = (name, [as, where]) => {
    const part = PARTS[name], home = kinds.find((c) => CHROMES[c].name === where.split(',')[0]) || 'tray', set = withDefaults(name), draw = (on) => part.draw(app, { ...set, ...(part.options?.on && { on }) }, as);
    let inner = draw(false) + (part.options?.on ? draw(true) : '');
    if (name === 'crop') inner = `<div class="wc-blank">${inner}</div>`;
    else if (part.group === 'frame' && name !== 'grip' && as === 'facts') inner = `<div class="vw-head">${inner}</div>`;
    else if (name === 'grip') inner = `<div class="wc-blank">${inner}</div>`;
    else if (['side', 'edge', 'pager', 'bar', 'cells'].includes(as) && name !== 'foot') inner = `<aside class="vw-side">${/^<button/.test(inner) ? `<div class="sb">${inner}</div>` : inner}</aside>`;
    else if (as === 'fill') inner = `${inner}`;
    else if (as === 'text') inner = `<div class="sbar">${inner}</div>`;
    else if (as === 'line') inner = `<div class="vw-head"><div class="vw-facts">${inner}</div></div>`;
    else if (name !== 'foot') inner = `<div class="vc vc--${home}">${part.key ? `<div class="vc-ctl">${inner}</div>` : inner}</div>`;
    return `<div class="wc-cell"><div class="vw vw--${home} wc-bit">${inner}</div><small>${where || 'Any window'}</small></div>`;
  };
  for (const [g, [kanji, title, note]] of Object.entries(GROUPS)) add(kanji, title, note, '<div class="wc-stack">' + Object.entries(PARTS).filter(([, p]) => p.group === g).map(([name, p]) =>
    `<div class="wc-part">${caption(p.name, `${p.note} Made of ${p.is.join(', ')}.`)}<div class="wc-cells">${forms(name).map((f) => cell(name, f)).join('')}</div></div>`).join('') + '</div>');
  add('合', 'Mix them', 'Any part goes in any window. Here Slide takes a menu bar and a status line, and Section the way back and a path', `<div class="wc-stack"><div>${sample('slide', { parts: ['app', 'menu', ...CHROMES.slide.shows.filter((p) => p !== 'id'), 'foot'] })}</div><div>${sample('section', { parts: ['app', 'nav', 'path', ...CHROMES.section.shows.filter((p) => p !== 'id'), 'wins', 'snap', 'full'] })}</div></div>`);
  write('ChromeParts', `${Object.keys(PARTS).length} parts of a window: app menu, pages, open files, path, search, read-only, pin and more, each made of components of the system, in the forms that the windows use`, themed(out.join('')), 7200);
}

// ---------- the snippets: the same windows around an app without a name ----------

{
  const plain = { kanji: '仮', name: 'Name', id: 'VS-NM-01', version: '1.0.0', title: ['Title', 'Description'], path: ['Section', 'Title'], other: 'Other', pages: [['grid', 'All items', '12'], ['star', 'Favourites', ''], ['clock', 'Recent', '']],
    files: [['File one', 'file'], ['File two', 'file']], find: 'Search', work: '1 of 2', state: 'Ready', facts: '12 items', at: '1 of 12', body: (head = true) => `${head ? '<div class="vb-hd"><h3>Title</h3><span>Description</span></div>' : ''}<p>Description text.</p>` };
  for (const [name, chrome, parts, rest] of [['WindowChrome', 'tray', ['pages', 'foot', 'grip'], { edges: 'on', fit: false }], ['AppWindow', 'section', ['id', 'pages', 'foot'], { fit: false }],
    ['ChromeParts', 'tray', ['app', 'nav', 'path', 'menu', 'find', 'loom', 'lock', 'alerts', 'panel', 'pages', 'pin', 'snap', 'full', 'foot'], {}]])
    writeFileSync(join(root, 'components', name, 'snippet.html'), `${formatHtml(win(chrome, parts, plain, rest))}\n`);
}

// ---------- the drawings that the explorer needs in the browser ----------

more();
for (const c of kinds) for (const a of Object.values(APPS)) win(c, Object.keys(PARTS), a);
writeFileSync(join(root, 'scripts/windows/glyphs.json'), `${JSON.stringify(Object.fromEntries(Object.entries(used).sort()), null, 1)}\n`);
