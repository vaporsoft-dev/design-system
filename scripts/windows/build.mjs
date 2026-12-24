// Writes the pages of AppWindow, WindowChrome and ChromeParts and the title bars of the page examples from the chromes
// and parts beside this file, and the drawings that the window explorer needs. Run by: npm run generate
import { globSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { CHROMES, STATES, bar, win } from './chromes.js';
import { GROUPS, KEYS, PARTS, button, cap, foot, g12, g24, more, seal, useGlyphs, withDefaults } from './parts.js';
import { APPS, stat } from './samples.js';

const root = join(dirname(fileURLToPath(import.meta.url)), '../..');
const used = {};
useGlyphs((name) => used[name] ??= (() => {
  const [file] = globSync(`icons/glyphs/current/*/${name}-16.svg`, { cwd: root });
  if (!file) throw new Error(`scripts/windows: there is no glyph ${name}`);
  return /<svg[^>]*>([\s\S]*)<\/svg>/.exec(readFileSync(join(root, file), 'utf8'))[1];
})());

const label = (n, kanji, name, note) => `<div class="vwg-k"><b>${String(n).padStart(2, '0')}</b><span class="vwg-kj" lang="ja">${kanji}</span><span class="vwg-nm">${name}</span><span class="vwg-nt">${note}</span></div>`;
const appOf = (chrome) => APPS[CHROMES[chrome].app];
/** A chrome with its sample app. The pin is on where there is one. */
const sample = (chrome, { parts = CHROMES[chrome].shows, side = true, ...rest } = {}) => {
  const app = appOf(chrome);
  return win(chrome, parts, app, { body: app.body(), side: side && app.side ? app.side() : '', ...rest });
};

function write(name, subtitle, body, height, head) {
  const file = join(root, 'components', name, 'preview.html');
  let old = ''; // keep the chapter head the page has
  try { old = /<div class="ch9">[\s\S]*?<!--\/ch9-->/.exec(readFileSync(file, 'utf8'))[0].replace(/<p class="ch9-s">[\s\S]*?<\/p>/, () => `<p class="ch9-s">${subtitle}</p>`); } catch { old = head(subtitle); }
  writeFileSync(file, `<!-- @dsCard group="Windows and surfaces" height=${height} subtitle="${subtitle}" -->\n<div class="dual one st"><div data-theme="">${old}${body}</div></div>\n`);
}

// ---------- AppWindow: each design as a working app ----------

{
  const out = [], kinds = Object.keys(CHROMES).filter((c) => c !== 'tool');
  const add = (kanji, name, note, body) => out.push(label(out.length + 1, kanji, name, note) + body);
  for (const c of kinds) { const { name, system, kanji, note } = CHROMES[c]; add(kanji, system === 'our own' ? `Vaporsoft ${name}` : `${name} · ${system}`, note, sample(c)); }

  // Two that stand beside each other.
  const n = out.length, tool = APPS.tool;
  out.push('<div class="vwg-2"><div>' + label(n + 1, CHROMES.tool.kanji, 'Tool palette', CHROMES.tool.note) + '<div style="display:flex;gap:20px;flex-wrap:wrap;align-items:flex-start">' + sample('tool') +
    win('tool', ['fold'], { ...tool, name: 'Layers · floating' }, { cls: 'float', body: '<div class="vb-tool"><label>Opacity<span class="iw sm"><input value="64 %" aria-label="Opacity"></span></label></div>' }) + '</div></div><div>' +
    label(n + 2, '問', 'Dialog', 'Close only, kanji mark, carmine rule on the leading edge') + `<div class="vw vw--dlg"><header class="vc vc--dlg"><span class="vc-kj" lang="ja" aria-hidden="true">消</span><span class="vc-t">Delete 3 exports?</span><div class="vc-ctl">${cap('close')}</div></header>` +
    '<div class="vw-body" style="display:block"><p class="vw-dlg-b" style="margin:0">loom-4k.png and 2 more will be removed from this computer. You can\'t undo this.</p><div class="vw-dlg-f"><a class="btn sm">Cancel</a><a class="btn sm d">Delete 3 files</a></div></div></div></div></div>');
  const own = `<div class="vc-ctl">${['min', 'max', 'close'].map((k) => cap(k)).join('')}</div>`;
  let at = n + 2;
  const next = (kanji, name, note, body) => out.push(label(++at, kanji, name, note) + body);
  next('端', 'Terminal', 'Kata CLI · the tab strip is the title bar, carmine marks the live shell',
    `<div class="vw vw--term"><header class="vc vc--term"><nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true"><span class="p">&gt;_</span>pwsh · kata</button><button class="vc-tab" role="tab" aria-selected="false"><span class="p">$</span>bash · studio-mac</button></nav><button class="vc-add" aria-label="New tab">${g12('plus')}</button>${own}</header>` +
    '<div class="vw-body" style="display:block"><pre><span class="p">PS&gt;</span> akira sensors --group cpu,gpu\n<span class="m"># 2 groups · 1 Hz · ETW</span>\ncpu.package.temp   61.5 °C\ngpu.core.temp      54.0 °C\n<span class="ok">✓ loom online</span>\n<span class="p">PS&gt;</span> <span class="cur"></span></pre></div></div>');
  next('網', 'Browser', 'vaporsoft.dev · square tabs over an address bar, the active tab joins the page',
    `<div class="vw "><header class="vc vc--web"><nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true">${seal('仮')}Vaporsoft · Akira</button><button class="vc-tab" role="tab" aria-selected="false">${seal('彩')}NFTY releases</button></nav>${own}</header>` +
    `<div class="vw-addr"><button class="vc-k" aria-label="Back">${g24('chevron-left')}</button><button class="vc-k" aria-label="Forward">${g24('chevron-right')}</button><button class="vc-k" aria-label="Reload">${g24('refresh')}</button><span class="vw-url">${g24('lock')}<b>vaporsoft.dev</b>/akira<span class="vw-url-k" lang="ja">彰</span></span></div>` +
    `<div class="vw-body"><div class="vb-main"><div class="vb-ttl"><b>Akira</b><small>Hardware fabric · 1.4.1</small></div><div class="vb-stats">${stat('Snapshot types', '26', '', 100)}${stat('Providers', '1', '', 33)}${stat('Surfaces', '2', '', 66)}${stat('Licence', 'MIT', '', 100)}</div></div></div></div>`);
  next('静', 'Not in use', 'Click a window to bring it forward: the carmine moves, the others go quiet',
    `<div class="vwg" style="gap:12px">${kinds.map((c, i) => sample(c, { parts: CHROMES[c].shows.filter((p) => ['nav', 'path', 'id', 'pin'].includes(p)), cls: `${i ? 'un ' : ''}is-min${APPS[CHROMES[c].app].side ? ' no-side' : ''}`, side: false })).join('')}</div>`);
  const row = (c) => {
    const acts = { shoji: ['close', 'min', 'max'], studio: ['pin', 'min', 'max', 'close'], tool: ['fold', 'close'] }[c] || ['min', 'max', 'close'], hot = c === 'tool' ? 'fold' : 'max';
    const cell = (states = {}, un = '') => {
      const keys = `<div class="vc-ctl">${acts.map((k) => cap(k, { cls: states[k] })).join('')}</div>`;
      return `<div class="vw${un}"><div class="vc vc--${c}">${c === 'shoji' ? `<div class="vc-lead">${keys}</div>` : keys}</div></div>`;
    };
    return `<div class="lbl">${CHROMES[c].name}</div>${cell()}${cell({ [hot]: 'is-hover' })}${cell({ [hot]: 'is-press' })}${cell({ close: 'is-hover' })}${cell({}, ' un')}`;
  };
  next('態', 'Control states', 'Every key is a real button: hover, press and close hover work live',
    `<div class="vst"><div>Chrome</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Close hover</div><div>Not in use</div>${Object.keys(CHROMES).map(row).join('')}</div>`);
  const names = [...Object.values(CHROMES).map((c) => c.name), 'Dialog', 'Terminal'];
  write('AppWindow', `Nine window designs, each shown as a working app: ${names.join(', ')} and Browser`, `<div class="vwg">${out.map((o) => `<section>${o}</section>`).join('')}</div>`, 3000);
}

// ---------- the title bars of the page examples ----------

for (const [name, chrome, app] of [['AppShell', 'plate', { ...APPS.nfty, sub: 'Library' }], ['SettingsScreen', 'plate', { ...APPS.nfty, name: 'Settings', sub: 'NFTY' }], ['KataConsole', 'studio', APPS.kata], ['NftyExport', 'plate', { ...APPS.nfty, sub: 'Wallpapers' }]]) {
  const file = join(root, 'components', name, 'preview.html'), html = readFileSync(file, 'utf8'), old = /<header class="vc vc--in[\s\S]*?<\/header>/;
  if (!old.test(html)) throw new Error(`${name}: no title bar found`);
  writeFileSync(file, html.replace(old, () => bar(chrome, chrome === 'studio' ? ['id'] : [], app, { fit: false }).replace('<header class="vc', '<header class="vc vc--in')));
}

// ---------- WindowChrome: the chromes for a window of your own ----------

const pane = (inner) => `<p class="wc-p">${inner}</p>`;
const caption = (name, note) => `<p class="wc-cap"><b>${name}</b>${note}</p>`;
const sections = () => { const out = []; return { out, add: (kanji, name, note, body) => out.push(`<section>${label(out.length + 1, kanji, name, note)}${body}</section>`) }; };
const themed = (kit) => `<div class="wc-themes">${['light', 'dark'].map((t) => `<div class="wc-th" data-theme="${t}"><span class="wc-th-l">${t}</span><div class="vwg">${kit}</div></div>`).join('')}</div>`;

{
  const { out, add } = sections();
  const names = Object.values(CHROMES).map((c) => c.name);
  add('型', 'The chromes', 'Six title bars and frames. Pick one for the whole app; the second window shows it not in use', '<div class="wc-stack">' + Object.entries(CHROMES).map(([c, { name, system, about, shows }]) =>
    `<div>${caption(`${name} · ${system}`, about)}<div class="wc-pair${c === 'tool' ? ' wc-pair--even' : ''}">${sample(c)}${sample(c, { parts: shows.filter((p) => p !== 'panel'), cls: 'un no-side', side: false })}</div></div>`).join('') + '</div>');

  const anatomy = [['vw', 'Frame, closed on all sides'], ['vc vc--plate', 'Title bar, with the class of its chrome; .vc-drag fills the free space you grab'],
    ['vc-brand', 'App mark and name as one button: the app menu, or home'], ['vc-menu · vc-mi', 'Menu bar in the title bar, role=menubar'],
    ['vc-find', 'Search or command field'], ['vc-k', 'Square keys before the captions'], ['vc-more', "Takes what doesn't fit, by the width of the window"],
    ['vc-ctl · vc-b', 'Caption keys: snap, pin, full screen, collapse, minimise, maximise, close'], ['vw-foot', 'Status line'], ['vw-edges · vw-grip', 'Resize edges (shown hatched here) and corner grip']];
  add('体', 'Anatomy', 'Built left to right, with the caption keys last. What you can add is in Chrome Parts', win('plate', ['app', 'menu', 'find', 'alerts', 'panel', 'snap', 'pin', 'full', 'grip'], appOf('plate'), {
    edges: 'show', set: { find: { field: true } }, foot: foot('Ready', '2.13.0'),
    body: `<dl class="wc-parts">${anatomy.map(([c, d], i) => `<dt><b>${String(i + 1).padStart(2, '0')}</b><code>.${c}</code></dt><dd>${d}</dd>`).join('')}</dl>`,
  }));

  const keys = [['Minimise', 'min', 'min'], ['Maximise', 'max', 'max'], ['Restore', 'max', 'restore'], ['Full screen', 'full', 'full'], ['Exit full screen', 'full', 'unfull'],
    ['Keep on top', 'pin', 'pin'], ['Collapse', 'fold', 'fold'], ['Expand', 'fold', 'unfold'], ['Snap layouts', 'snap', 'snap'], ['Close', 'close', 'close']];
  const key = (name, act, glyph, cls = '', attrs = '') => `<div><div class="vc vc--plate"><div class="vc-ctl">${button(`vc-b${cls ? ` ${cls}` : ''}`, g12(glyph), name, `data-act="${act}"${attrs ? ` ${attrs}` : ''}`)}</div></div></div>`;
  add('鍵', 'Caption keys', 'Square cells, bare 12 px glyphs. Close turns carmine; a pinned key shows carmine at rest', '<div class="wc-scroll"><div class="vst wc-keys"><div>Key</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Focus</div><div>Disabled</div>' +
    keys.map(([n, act, g]) => `<div class="lbl">${n}<code>${act}</code></div>${key(n, act, g, '', act === 'pin' ? 'aria-pressed="true"' : '')}${['is-hover', 'is-press', 'is-focus'].map((s) => key(n, act, g, s)).join('')}${key(n, act, g, '', 'disabled')}`).join('') + '</div></div>');

  const states = { '': ['In use', 'Carmine and full ink mark the window in use'], ...STATES }, noted = { ...APPS.kata, sub: 'sensors' };
  add('態', 'Frame states', 'Classes on .vw. A host reports its real state with a vs:window-state event, which sets them', '<div class="wc-tiles">' + Object.entries(states).filter(([cls]) => cls !== 'no-side').map(([cls, [n, d]]) =>
    `<div>${caption(n, d)}${win('plate', ['full', 'grip'], noted, { body: pane('Window body'), cls, edges: 'on' })}</div>`).join('') + '</div>');

  const many = ['app', 'nav', 'path', 'views', 'find', 'loom', 'lock', 'wins', 'alerts', 'acct', 'pin', 'full'];
  add('幅', 'Narrow windows', "The same bar at three widths. What doesn't fit moves into the More key, by the width of the window",
    `<div class="wc-stack">${['l', 'm', 's'].map((s) => `<div class="wc-w wc-w--${s}">${win('plate', many, APPS.nfty, { cls: 'is-min' })}</div>`).join('')}</div>`);
  add('動', 'Move and resize, live', 'data-vw-drag moves a window by its bar, data-vw-resize lets its edges and grip resize it. Click a window to bring it forward', '<div class="wc-desk">' +
    win('plate', ['snap', 'pin', 'grip'], { ...APPS.kata, sub: 'sensors · live' }, { set: { pin: { on: false } }, cls: 'wc-w1', attrs: ' data-vw-drag data-vw-resize', edges: 'on', body: pane('Drag this bar. Double-click it to maximise. Pull any edge or the grip. Snap it to a side. Tab to a key and press it.') }) +
    win('tool', ['fold'], APPS.tool, { cls: 'un wc-w2', attrs: ' data-vw-drag data-vw-resize', edges: 'on', body: pane('A tool palette: collapse folds it to its bar.') }) + '</div>');
  add('殻', 'Shell window', '.vw--shell: the frame is the whole window of an Electron, Tauri or WebView2 app', '<div class="wc-host"><span class="wc-host-l">Host window · 100% of the viewport</span>' +
    win('selvedge', ['app', 'views', 'menu', 'alerts'], appOf('selvedge'), { cls: 'vw--shell', edges: 'show', foot: foot('Ready', 'Electron · Tauri · WebView2'), body: pane('The bar and the spine are the OS drag region (app-region: drag); their keys, menus and fields are not. Edges sit just inside the window.') }) + '</div>');
  write('WindowChrome', `Six title bars and frames for a window of your own: ${names.slice(0, -1).join(', ')} and ${names.at(-1)}, with every window state`, themed(out.join('')), 7600);
}

// ---------- ChromeParts: each part in every chrome ----------

{
  const { out, add } = sections();
  add('合', 'Mix them', 'Any part goes in any chrome. Here Shoji takes the crop marks of Studio, and Studio the path of Plate', `<div class="wc-stack"><div>${sample('shoji', { parts: ['panel', 'nav', 'path', 'lock', 'alerts', 'pin', 'crop'] })}</div><div>${sample('studio', { parts: ['app', 'nav', 'path', 'loom', 'wins', 'snap', 'pin', 'full'] })}</div></div>`);

  // One part alone in a bar of a chrome. A switch shows both ways.
  const cell = (name, c) => {
    const part = PARTS[name], app = { ...appOf(c), state: 'Ready', facts: '1.4' }, chrome = CHROMES[c], both = part.options?.on, draw = (on) => part.draw(app, { ...withDefaults(name), ...(both && { on }) });
    let inner = draw(false) + (both ? draw(true) : '');
    if (part.frame) inner = `<div class="vw${chrome.frame ? ` ${chrome.frame}` : ''}">${part.frame === 'head' ? inner : ''}<div class="wc-blank"></div>${part.frame === 'foot' ? (name === 'foot' ? '' : foot('Ready', '1.4')) + inner : ''}</div>`;
    else inner = `<div class="vc vc--${chrome.spine?.includes(name) ? 'spine' : c}">${part.key ? `<div class="vc-ctl">${inner}</div>` : inner}</div>`;
    return `<div class="wc-cell">${inner}<small>${chrome.name}</small></div>`;
  };
  for (const [g, [kanji, title, note]] of Object.entries(GROUPS)) add(kanji, title, note, '<div class="wc-stack">' + Object.entries(PARTS).filter(([, p]) => p.group === g).map(([name, p]) =>
    `<div class="wc-part${p.wide ? ' wc-part--wide' : ''}">${caption(p.name, p.note)}<div class="wc-cells">${Object.keys(CHROMES).map((c) => cell(name, c)).join('')}</div></div>`).join('') + '</div>');

  const states = [['Rest'], ['Hover', 'is-hover'], ['Pressed', 'is-press'], ['Focus', 'is-focus'], ['On', '', 'on'], ['Not in use', '', 'un'], ['Off', '', 'off']];
  add('態', 'States', 'A key of the bar and a key of the window, in every chrome', `<div class="wc-scroll"><div class="wc-states"><div>Chrome</div>${states.map(([n]) => `<div>${n}</div>`).join('')}` + Object.entries(CHROMES).map(([c, { name, frame }]) => `<div class="lbl">${name}</div>` + states.map(([n, cls = '', k]) => {
    const on = k === 'on' || k === 'un', off = k === 'off' ? 'disabled' : '';
    return `<div><div class="vw${k === 'un' ? ' un' : ''}${frame ? ` ${frame}` : ''}"><div class="vc vc--${c}">${button(`vc-k${cls ? ` ${cls}` : ''}`, g24('panel-left'), `Side panel, ${n.toLowerCase()}`, `aria-pressed="${on}"${off && ` ${off}`}`)}<div class="vc-ctl">${cap('pin', { cls, attrs: off, on })}</div></div></div></div>`;
  }).join('')).join('') + '</div></div>');
  write('ChromeParts', `${Object.keys(PARTS).length} parts to add to a title bar: app menu, path, tabs, views, read-only switch, pin and more, each in every chrome`, themed(out.join('')), 8200,
    (subtitle) => `<div class="ch9"><span class="ch9-k" lang="ja" aria-hidden="true">部</span><span class="ch9-e"><b>10</b>Windows and surfaces<em>/</em>Windows and panes</span><i class="pid">VS-WS-21</i><p class="ch9-s">${subtitle}</p></div><!--/ch9-->`);
}

// ---------- the drawings that the explorer needs in the browser ----------

more();
writeFileSync(join(root, 'scripts/windows/glyphs.json'), `${JSON.stringify(Object.fromEntries(Object.entries(used).sort()), null, 1)}\n`);
