// What a window can hold. Each part is one entry here: a component of the design system, in the forms that a window needs.
// The pages of AppWindow, WindowChrome and ChromeParts (build.mjs), the Storybook window explorer
// (stories/window-explorer.js) and their check (check.mjs) all read this list, so a part added here is in all of them.
// It runs in Node and in the browser, and knows nothing of either.

// ---------- pieces ----------

const G12 = { // 12 px window glyphs, 1 px stroke, square caps
  min: 'M2 6.5h8', max: 'M2.5 2.5h7v7h-7z', restore: 'M4.5 2.5h5v5M2.5 4.5h5v5h-5z', close: 'M2.5 2.5l7 7M9.5 2.5l-7 7',
  pin: 'M4 1.5h4M5 1.5v4L3 7.5h6L7 5.5v-4M6 7.5v3.5', full: 'M2 5V2h3M7 2h3v3M10 7v3H7M5 10H2V7', unfull: 'M4.5 1.5v3h-3M7.5 1.5v3h3M10.5 7.5h-3v3M1.5 7.5h3v3',
  fold: 'M3 4.5l3 3 3-3', unfold: 'M3 7.5l3-3 3 3', snap: 'M1.5 2.5h4v7h-4zM7.5 2.5h3v2.5h-3zM7.5 7h3v2.5h-3z', plus: 'M6 2v8M2 6h8',
};
let glyphs = () => { throw new Error('useGlyphs comes first'); };
/** Says where the drawings of the 24 grid icons come from: a function from a name to the inside of its 16 px svg. */
export const useGlyphs = (from) => { glyphs = from; };

export const at = (name, value) => (value ? ` ${name}="${value}"` : '');
export const g12 = (name, cls = '') => `<svg${at('class', cls)} viewBox="0 0 12 12" aria-hidden="true"><path d="${G12[name]}"/></svg>`;
export const icon = (name, cls = '') => `<svg class="i${cls ? ` ${cls}` : ''}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true">${glyphs(name)}</svg>`;
export const button = (cls, inner, label = '', attrs = '') => `<button${at('class', cls)} type="button"${at('aria-label', label)}${at('title', label)}${attrs ? ` ${attrs}` : ''}>${inner}</button>`;
export const DRAG = '<span class="vc-drag"></span>';
export const seal = (kanji) => `<span class="vc-seal" lang="ja" aria-hidden="true">${kanji}</span>`;
/** The name of the app as the product marks write it: the last letter in carmine. as 'display' is the wide type of a title. */
export const name = (a, as) => (as === 'display' ? `<span class="vc-nm vc-nm--d">${a.name.toUpperCase()}</span>` : `<span class="vc-nm">${a.name.toLowerCase().slice(0, -1)}<b>${a.name.toLowerCase().slice(-1)}</b></span>`);
export const key = (glyph, label, attrs, cls = '', extra = '') => button(`ib2${cls ? ` ${cls}` : ''}`, icon(glyph) + extra, label, attrs);
const POPUP = 'aria-haspopup="menu" aria-expanded="false"';
const opens = (opener, box, cls = '') => `<div class="vc-mw${cls ? ` ${cls}` : ''}">${opener}${box}</div>`;
const bool = (on) => (on ? 'true' : 'false');
const badge = (n) => (n ? `<span class="vc-n">${n}</span>` : '');
const both = (glyph, off, alt, on) => `${icon(glyph, 'vc-g-rest')}<span class="vc-g-rest">${off}</span>${icon(alt, 'vc-g-alt')}<span class="vc-g-alt">${on}</span>`;

// A menu: each line is [text, keys, icon], and null is a line between two groups.
const menu = (label, items, cls = '') => `<div class="mnu${cls ? ` ${cls}` : ''}" role="menu" aria-label="${label}">` + items.map((i) => (i === null ? '<div class="msep" role="separator"></div>'
  : `<div class="mi" role="menuitem" tabindex="-1">${i[2] ? icon(i[2]) : ''}${i[0]}${i[1].length ? `<span class="kc">${i[1].map((k) => `<span class="kbd">${k}</span>`).join('')}</span>` : ''}</div>`)).join('') + '</div>';

// The lines of a Sidebar, and the picture of a file: an icon of the set by its name, or a drawing.
const line = (pic, label, { on = false, n = '', open = 0, here = false } = {}) => `<a class="sb-i${on ? ' on' : ''}" href="#"${on && here ? ' aria-current="page"' : ''} title="${label}"${open ? ` data-open="${open}"` : ''}>${pic}<span>${label}</span>${n ? `<span class="mu">${n}</span>` : ''}</a>`;
const side = (label, items, cls = '') => `<nav class="sb${cls ? ` ${cls}` : ''}" aria-label="${label}">${items.join('')}</nav>`;
const pic = (p) => (p.startsWith('<') ? p : icon(p));

// ---------- the keys of the window ----------

const LABEL = { min: 'Minimise', max: 'Maximise', full: 'Full screen', pin: 'Keep on top', fold: 'Collapse', snap: 'Snap layouts', close: 'Close' };
const TOGGLED = { max: 'restore', full: 'unfull', fold: 'unfold' };
const SNAP = [[['Left half', 0, 0, .5, 1], ['Right half', .5, 0, .5, 1]],
  [['Left two thirds', 0, 0, .6667, 1], ['Right third', .6667, 0, .3333, 1]],
  [['Left third', 0, 0, .3333, 1], ['Middle third', .3333, 0, .3334, 1], ['Right third', .6667, 0, .3333, 1]],
  [['Left half', 0, 0, .5, 1], ['Top right', .5, 0, .5, .5], ['Bottom right', .5, .5, .5, .5]]];

/** A key of the window. One that toggles carries both glyphs, unless glyph picks one. */
export function cap(act, { cls = '', attrs = '', on = false, glyph } = {}) {
  const inner = glyph || !TOGGLED[act] ? g12(glyph || act) : g12(act, 'vc-g-rest') + g12(TOGGLED[act], 'vc-g-alt');
  if (act === 'pin') attrs += ` aria-pressed="${bool(on)}"`;
  if (act === 'fold') attrs += ' aria-expanded="true"';
  if (act === 'snap') attrs += ` ${POPUP}`;
  const b = button(`vc-b${cls ? ` ${cls}` : ''}`, inner, LABEL[act], `data-act="${act}" ${attrs.trim()}`.trim());
  if (act !== 'snap') return b;
  const zones = SNAP.map((layout) => `<div>${layout.map(([n, x, y, w, h]) => `<button type="button" role="menuitem" aria-label="${n}" style="--x:${x};--y:${y};--w:${w};--h:${h}"></button>`).join('')}</div>`).join('');
  return opens(b, `<div class="mnu vc-snap at-end" role="menu" aria-label="Snap layouts">${zones}</div>`);
}

/** The More key. It takes what does not fit. */
export const more = () => `<div class="vc-mw vc-more" hidden>${key('more', 'More', POPUP)}<div class="mnu at-end" role="menu" aria-label="More"></div></div>`;

// ---------- the parts ----------

export const GROUPS = {
  name: ['名', 'Name and place', 'Which app, which document, and the way back'],
  round: ['巡', 'Getting around', 'Pages, open files, menus and search'],
  state: ['況', 'State and people', 'What is going on, and who is here'],
  keys: ['鍵', 'Window keys', 'Added before minimise, maximise and close'],
  frame: ['枠', 'Frame', 'What stands round and below the page'],
};

/**
 * group: its heading, one of GROUPS.   name, note: how it is called, and what it is for.   is: the components it is made of.
 * mark: a selector that finds it in a window, in every form.
 * draw(app, options, as): its markup. as is the form a window asks for, one of forms; without it the first one.
 *   A part with key: true is a key of the window, and one with frame: true stands round the page.
 * options: what can be set on it, as { name: { label, at, min, max } }. at is the value it starts with: true or false makes a switch, a number a slider.
 * wide: takes a whole line on the page of the parts.
 * xaml(app, options): how Avalonia, WPF and WinUI 3 write it in the Tools of an AppWindow; or prop: the property of AppWindow that shows it.
 */
export const PARTS = {
  app: {
    group: 'name', name: 'App menu', is: ['Button', 'Menu'], note: 'The name of the app, with an arrow because it opens a menu.', mark: '[aria-label="App menu"]', forms: ['name', 'key'], xaml: () => '<vs:AppMenu Menu="{StaticResource AppMenu}"/>',
    draw: (a, o, as) => opens(as === 'key' ? key('menu', 'App menu', POPUP) : button('btn sm g vc-app', name(a) + icon('chevron-down'), 'App menu', POPUP),
      menu(a.name, [['New window', ['Ctrl', 'N'], 'window-new'], ['Open…', ['Ctrl', 'O'], 'folder-open'], ['Preferences', ['Ctrl', ','], 'settings'], null, [`About ${a.name}`, [], 'info']], as === 'key' ? 'at-end' : '')),
  },
  nav: {
    group: 'name', name: 'Back and next', is: ['ButtonGroup'], note: 'Steps through where you have been.', mark: '[aria-label=History]', forms: ['plain', 'box'], xaml: () => '<vs:HistoryKeys CanGoBack="True"/>',
    draw: (a, o, as) => `<div class="${as === 'box' ? 'bgroup sv-bar' : 'vc-g'}" role="group" aria-label="History">${key('chevron-left', 'Back')}${key('chevron-right', 'Next', 'disabled')}</div>`,
  },
  path: {
    group: 'name', name: 'Path', is: ['Breadcrumb'], note: 'Where you are. Each step but the last is a link.', mark: '.bc', wide: true, forms: ['quiet', 'mono'], xaml: () => '<vs:PathBar ItemsSource="{Binding Path}"/>',
    draw: (a, o, as) => `<nav class="bc${as === 'mono' ? '' : ' sv-quiet'}" aria-label="Path">${a.path.map((s, i) => (i === a.path.length - 1 ? `<span aria-current="page">${s}</span>` : `<a href="#">${s}</a>`)).join('<span class="sp2" aria-hidden="true">/</span>')}</nav>`,
  },
  id: {
    group: 'name', name: 'Document number', is: ['Motifs'], note: 'The number of the app or of a document, in mono.', mark: '.idx', xaml: (a) => `<vs:DocumentId Text="${a.id}"/>`,
    draw: (a) => `<span class="idx">${a.id.replace(/^\w+/, '<b>$&</b>')}</span>`,
  },
  pages: {
    group: 'round', name: 'Pages', is: ['Sidebar', 'ButtonGroup', 'Tabs', 'Pager'], note: 'The two to six main pages of the app. Each window shows them its own way.', mark: '[aria-label=Pages]', wide: true, forms: ['seg', 'side', 'edge', 'plate', 'pager'],
    xaml: (a) => `<vs:ViewSwitcher SelectedIndex="0">\n${a.pages.map(([i, n, c]) => `  <vs:ChromeKey Icon="${i}" Text="${n}"${c ? ` Count="${c}"` : ''}/>`).join('\n')}\n</vs:ViewSwitcher>`,
    draw: (a, o, as) => (as === 'side' || as === 'edge' ? side('Pages', a.pages.map(([i, n, c], x) => {
      const item = line(icon(i), n, { on: !x, n: c, here: true, open: as === 'edge' && !x ? 2 : 0 });
      return as === 'edge' && !x ? opens(item, menu(`Windows of ${n}`, [[a.path.at(-1), [], ''], [a.other, [], ''], null, ['New window', ['Ctrl', 'N'], '']]), 'vc-fly') : item;
    }), as === 'edge' ? 'sv-edge' : '')
      : as === 'pager' ? `<nav class="pgr2-v" aria-label="Pages">${a.pages.map(([, n], x) => `<a class="pgr2-i${x ? '' : ' on'}" href="#"><i></i><span>${String(x + 1).padStart(2, '0')}</span>${n}</a>`).join('')}</nav>`
        : as === 'plate' ? `<div class="tabs sv-plate" role="tablist" aria-label="Pages">${a.pages.map(([i, n], x) => button('', `${icon(i)}<span>${n}</span>`, '', `role="tab" aria-selected="${bool(!x)}" title="${n}"`)).join('')}</div>`
          : `<div class="seg" role="group" aria-label="Pages">${a.pages.map(([i, n], x) => button('', `${icon(i)}<span>${n}</span>`, '', `aria-pressed="${bool(!x)}" title="${n}"`)).join('')}</div>`),
  },
  files: {
    group: 'round', name: 'Open files', is: ['Tabs', 'Sidebar'], note: 'What is open, as tabs or as a list, with a key for a new one.', mark: '[aria-label="Open files"]', wide: true, forms: ['tabs', 'fill', 'side', 'edge', 'pics'], xaml: () => '<vs:ChromeTabs ItemsSource="{Binding Documents}" ShowAdd="True" ShowClose="True"/>',
    draw: (a, o, as) => {
      if (as === 'side' || as === 'edge') return side('Open files', a.files.map(([n, p]) => line(pic(p), n, { open: as === 'edge' ? 1 : 0 })), as === 'edge' ? 'sv-edge' : '');
      if (as === 'pics') return `<div class="vc-g" role="group" aria-label="Open files">${a.files.map(([n, p]) => button('ib2', pic(p), n)).join('')}</div>`;
      return `<div class="tabs${as === 'fill' ? ' sv-fill' : ''}" role="tablist" aria-label="Open files">${a.files.map(([n, p], i) => `<button type="button" role="tab" aria-selected="${bool(!i)}">${pic(p)}<span>${n}</span>${icon('close', 'x')}</button>`).join('')}</div>${as === 'fill' ? '' : key('plus', 'New')}`;
    },
  },
  menu: {
    group: 'round', name: 'Menu bar', is: ['Button', 'Menu'], note: 'File, Edit and the rest, inside the bar.', mark: '[role=menubar]', wide: true, prop: ['Menu', '{StaticResource MainMenu}'],
    draw: () => `<nav class="vc-menu" role="menubar" aria-label="Main menu">${['File', 'Edit', 'View', 'Help'].map((n) => opens(`<button class="btn sm g" type="button" role="menuitem" ${POPUP}><u>${n[0]}</u>${n.slice(1)}</button>`,
      menu(n, [['New window', ['Ctrl', 'N'], ''], ['Open…', ['Ctrl', 'O'], ''], ['Save', ['Ctrl', 'S'], ''], null, ['Close window', ['Alt', 'F4'], '']]))).join('')}</nav>`,
  },
  find: {
    group: 'round', name: 'Search', is: ['SearchField', 'Button'], note: 'A field where there is room for one, and a key where there is not.', mark: '[aria-label=Search]', wide: true, forms: ['field', 'key', 'side'], xaml: (a) => `<vs:CommandField Text="${a.find}" Hint="Ctrl K"/>`,
    draw: (a, o, as) => (as === 'key' ? key('search', 'Search') : as === 'side' ? `<div class="sb sv-edge"><button class="sb-i" type="button" aria-label="Search" title="Search">${icon('search')}<span>Search</span></button></div>`
      : `<span class="iw srch sm">${icon('search')}<input type="text" placeholder="${a.find}" aria-label="Search"><kbd class="kbd">Ctrl K</kbd></span>`),
  },
  lock: {
    group: 'state', name: 'Read-only', is: ['Button'], note: 'Shows whether the document can be edited, and is the switch.', mark: '.vc-lock', wide: true, forms: ['words', 'key'], xaml: (a, { on }) => `<vs:LockSwitch${on ? ' IsEditing="True"' : ''}/>`,
    options: { on: { label: 'Editing', at: false } },
    draw: (a, { on } = {}, as) => button(`${as === 'key' ? 'ib2' : 'btn sm'} vc-lock`, both('lock', 'Read-only', 'unlock', 'Editing'), '', `title="Lock or unlock editing" aria-pressed="${bool(on)}"`),
  },
  wins: {
    group: 'state', name: 'Other windows', is: ['Button', 'Badge', 'Menu'], note: 'Counts the other windows of the app and brings one forward.', mark: '[aria-label="2 other windows"]', xaml: () => '<vs:WindowList/>',
    draw: (a) => opens(key('window-stack', '2 other windows', POPUP, '', badge(2)),
      menu('Other windows', [[a.pages[1][1], [], 'window'], [a.pages[2][1], [], 'window'], null, ['Bring all forward', [], 'window-stack']], 'at-end')),
  },
  loom: {
    group: 'state', name: 'Work under way', is: ['Loader', 'Progress'], note: 'Nine squares that fill one after the other, or a bar with its name.', mark: '[aria-label=Exporting]', forms: ['loom', 'bar', 'cells', 'line'], xaml: (a, { value }) => `<vs:LoomProgress Title="Exporting" Value="${value}"/>`,
    options: { value: { label: 'Done', at: 62, min: 0, max: 100 } },
    draw: (a, { value = 62 } = {}, as) => {
      const role = `role="progressbar" aria-label="Exporting" aria-valuenow="${value}" aria-valuemin="0" aria-valuemax="100"`;
      if (as === 'line') return `<div class="leader" ${role}>Export<b>${value}%</b></div>`;
      if (as === 'bar' || as === 'cells') return `<div class="pbar${as === 'cells' ? ' sv-seg' : ''}" ${role}><div class="lab2"><span>${as === 'cells' ? a.work : 'Exporting'}</span><span>${value}%</span></div><div class="pg"><i style="--v:${value}%"></i></div></div>`;
      return `<span class="lmeter" ${role}><span class="g" style="--v:${value}%" aria-hidden="true">${'<i></i>'.repeat(9)}</span><span class="n">${value}%</span></span>`;
    },
  },
  alerts: {
    group: 'state', name: 'Alerts', is: ['Button', 'Badge'], note: 'A bell with a count.', mark: '[aria-label^=Alerts]', forms: ['key', 'side', 'text'], xaml: (a, { count }) => `<vs:AlertKey${count ? ` Count="${count}"` : ''}/>`,
    options: { count: { label: 'New', at: 3, min: 0, max: 12 } },
    draw: (a, { count = 3 } = {}, as) => {
      const label = count ? `Alerts, ${count} new` : 'Alerts';
      if (as === 'side') return `<button class="sb-i" type="button" aria-label="${label}">${icon('bell')}<span>Alerts</span>${count ? `<span class="mu">${count}</span>` : ''}</button>`;
      return as === 'text' ? button('vc-word', `${icon('bell')}${count || ''}`, label) : key('bell', label, '', '', badge(count));
    },
  },
  acct: {
    group: 'state', name: 'Account', is: ['Avatar'], note: 'Who is signed in.', mark: '[aria-label=Account]', forms: ['key', 'side', 'text'], xaml: () => '<vs:AccountKey Initials="CA"/>',
    draw: (a, o, as) => (as === 'text' ? button('vc-word', 'ca', 'Account') : as === 'side' ? '<button class="sb-i" type="button" aria-label="Account"><span class="av5 t-ink sm" aria-hidden="true">CA</span><span>Account</span></button>'
      : button('ib2', '<span class="av5 t-ink sm" aria-hidden="true">CA</span>', 'Account')),
  },
  panel: {
    group: 'state', name: 'Side panel', is: ['Button'], note: 'Shows and hides the side panel.', mark: '[data-vw-panel]', prop: ['ShowPanelKey', 'True'],
    draw: () => key('sidebar', 'Side panel', 'data-vw-panel aria-pressed="true"'),
  },
  pin: { group: 'keys', key: true, name: 'Pin to top', is: ['WindowChrome'], note: 'Keeps the window above the others.', mark: '[data-act=pin]', prop: ['ShowPin', 'True'], options: { on: { label: 'Pinned', at: false } }, draw: (a, { on } = {}) => cap('pin', { on }) },
  full: { group: 'keys', key: true, name: 'Full screen', is: ['WindowChrome'], note: 'Fills the display, and shows the way back.', mark: '[data-act=full]', prop: ['ShowFullScreen', 'True'], draw: () => cap('full') },
  fold: { group: 'keys', key: true, name: 'Roll up', is: ['WindowChrome'], note: 'Folds the window to its bar.', mark: '[data-act=fold]', prop: ['ShowCollapse', 'True'], draw: () => cap('fold') },
  snap: { group: 'keys', key: true, name: 'Snap layouts', is: ['WindowChrome', 'Menu'], note: 'Places on the screen for this window.', mark: '[data-act=snap]', prop: ['ShowSnap', 'True'], draw: () => cap('snap') },
  foot: { group: 'frame', name: 'Status', is: ['StatusBar'], note: 'State on the left, facts on the right.', mark: '[aria-label=Status]', wide: true, forms: ['bar', 'float', 'lines', 'facts'], content: (a) => `<vs:AppWindow.StatusBar>\n  <vs:StatusBar End="${a.facts}"><vs:Status Kind="Ok">${a.state}</vs:Status></vs:StatusBar>\n</vs:AppWindow.StatusBar>`,
    draw: (a, { inner = '' } = {}, as) => {
      if (as === 'facts') return `<div class="vw-facts" role="group" aria-label="Status"><div class="leader">Status<b>${a.state}</b></div>${inner}<div class="leader">Version<b>${a.version}</b></div></div>`;
      const now = `<span><i class="dot ok"></i>${a.state}</span>`, role = ' role="group" aria-label="Status"';
      if (as === 'float') return `<div class="sbar sv-float"${role}>${now}${inner}</div>`;
      if (as === 'lines') return `<div class="sbar"${role}><b class="vc-tag">${a.name.toLowerCase()}</b>${now}${[['/', 'find'], ['o', 'open'], ['?', 'keys']].map(([k, n]) => `<span class="vc-hint"><kbd class="kbd sv-text">${k}</kbd>${n}</span>`).join('')}<span class="r">${inner}<span>${a.version}</span></span></div>`;
      return `<div class="sbar"${role}>${now}<span>${a.version}</span><span class="r">${a.facts}</span></div>`;
    } },
  grip: { group: 'frame', name: 'Resize grip', is: ['WindowChrome'], note: 'A corner to pull.', mark: '.vw-grip',
    draw: () => '<span class="vw-grip" data-edge="se" aria-hidden="true"><svg viewBox="0 0 12 12"><path d="M11 4L4 11M11 8L8 11"/></svg></span>' },
  crop: { group: 'frame', name: 'Crop marks', is: ['Motifs'], note: 'Four corner marks round the page.', mark: '.vw-crop', draw: () => '<span class="vw-crop crop" aria-hidden="true"></span>' },
};

/** The keys of the window that a chrome has not by itself, in their order. */
export const KEYS = ['snap', 'pin', 'full', 'fold'];
export const withDefaults = (part, given) => Object.fromEntries(Object.entries(PARTS[part].options || {}).map(([n, o]) => [n, given?.[n] ?? o.at]));
