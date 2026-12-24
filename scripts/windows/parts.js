// What a title bar and its window can hold. Each part is one entry here, drawn once, whatever chrome it stands in.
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
export const g24 = (name, cls = '') => `<svg${at('class', cls)} viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true">${glyphs(name)}</svg>`;
export const button = (cls, inner, label = '', attrs = '') => `<button class="${cls}" type="button"${at('aria-label', label)}${at('title', label)}${attrs ? ` ${attrs}` : ''}>${inner}</button>`;
export const DRAG = '<span class="vc-drag"></span>';
export const seal = (kanji) => `<span class="vc-seal" lang="ja" aria-hidden="true">${kanji}</span>`;
export const text = (a) => `<span class="vc-t">${a.name}</span>`;
export const sub = (a) => (a.sub ? `<span class="vc-s">${a.sub}</span>` : '');
const POPUP = 'aria-haspopup="menu" aria-expanded="false"';
const opens = (key, box) => `<div class="vc-mw">${key}${box}</div>`;
const bool = (on) => (on ? 'true' : 'false');

// A menu: each line is [text, keys, icon], and null is a line between two groups.
const menu = (label, items, cls = '') => `<div class="mnu${cls ? ` ${cls}` : ''}" role="menu" aria-label="${label}">` + items.map((i) => (i === null ? '<div class="msep" role="separator"></div>'
  : `<div class="mi" role="menuitem" tabindex="-1">${i[2] ? g24(i[2], 'i') : ''}${i[0]}${i[1].length ? `<span class="kc">${i[1].map((k) => `<span class="kbd">${k}</span>`).join('')}</span>` : ''}</div>`)).join('') + '</div>';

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
  const key = button(`vc-b${cls ? ` ${cls}` : ''}`, inner, LABEL[act], `data-act="${act}" ${attrs.trim()}`.trim());
  if (act !== 'snap') return key;
  const zones = SNAP.map((layout) => `<div>${layout.map(([n, x, y, w, h]) => `<button type="button" role="menuitem" aria-label="${n}" style="--x:${x};--y:${y};--w:${w};--h:${h}"></button>`).join('')}</div>`).join('');
  return opens(key, `<div class="mnu vc-snap at-end" role="menu" aria-label="Snap layouts">${zones}</div>`);
}

/** The More key. It takes what does not fit. */
export const more = () => `<div class="vc-mw vc-more" hidden>${button('vc-k', g24('more'), 'More', POPUP)}<div class="mnu at-end" role="menu" aria-label="More"></div></div>`;

// ---------- the parts ----------

export const GROUPS = {
  name: ['名', 'Name and place', 'Which app, which document, and the way back'],
  round: ['巡', 'Getting around', 'Menus, documents, pages and search'],
  state: ['況', 'State and people', 'What is going on, and who is here'],
  keys: ['鍵', 'Window keys', 'Added before minimise, maximise and close'],
  frame: ['枠', 'Frame', 'What stands round and below the page'],
};

/**
 * group: its heading, one of GROUPS.   name, note: how it is called, and what it is for.
 * mark: a selector that finds it in a window.
 * draw(app, options): its markup. A part with key: true is a key of the window, and one with frame: true stands round the page:
 *   the chrome does not place them.
 * options: what can be set on it, as { name: { label, at, min, max } }. at is the value it starts with: true or false makes a switch, a number a slider.
 * wide: takes a whole line on the page of the parts.
 * xaml(app, options): how Avalonia, WPF and WinUI 3 write it in the Tools of an AppWindow; or prop: the property of AppWindow that shows it.
 */
export const PARTS = {
  app: {
    group: 'name', name: 'App menu', note: 'The mark and name of the app, with an arrow because it opens a menu.', mark: '.vc-brand', xaml: () => '<vs:AppMenu Menu="{StaticResource AppMenu}"/>',
    draw: (a) => opens(button('vc-brand', `${seal(a.kanji)}${text(a)}${g24('chevron-down', 'vc-cv')}`, `${a.name} menu`, POPUP),
      menu(a.name, [['New window', ['Ctrl', 'N'], 'window-new'], ['Open…', ['Ctrl', 'O'], 'folder-open'], ['Preferences', ['Ctrl', ','], 'settings'], null, [`About ${a.name}`, [], 'info']])),
  },
  nav: {
    group: 'name', name: 'Back and forward', note: 'Steps through where you have been.', mark: '[aria-label=Back]', xaml: () => '<vs:HistoryKeys CanGoBack="True"/>',
    draw: () => `<div class="vc-g">${button('vc-k', g24('chevron-left'), 'Back')}${button('vc-k', g24('chevron-right'), 'Forward', 'disabled')}</div>`,
  },
  path: {
    group: 'name', name: 'Path', note: 'Where you are. Each step is a button.', mark: '.vc-path', wide: true, xaml: () => '<vs:PathBar ItemsSource="{Binding Path}"/>',
    draw: (a) => `<nav class="vc-path" aria-label="Path">${a.path.map((s, i) => button('vc-step', s, '', i === a.path.length - 1 ? 'aria-current="page"' : '')).join(g24('chevron-right'))}</nav>`,
  },
  id: {
    group: 'name', name: 'Plate id', note: 'A document number between corner marks.', mark: '.vc-id', xaml: (a) => `<vs:PlateId Text="${a.id}"/>`,
    draw: (a) => `<span class="vc-id">${a.id}</span>`,
  },
  menu: {
    group: 'round', name: 'Menu bar', note: 'File, Edit and the rest, inside the bar.', mark: '.vc-menu', wide: true, prop: ['Menu', '{StaticResource MainMenu}'],
    draw: () => `<nav class="vc-menu" role="menubar" aria-label="Main menu">${['File', 'Edit', 'View', 'Help'].map((n) => opens(`<button class="vc-mi" type="button" role="menuitem" ${POPUP}><u>${n[0]}</u>${n.slice(1)}</button>`,
      menu(n, [['New window', ['Ctrl', 'N'], ''], ['Open…', ['Ctrl', 'O'], ''], ['Save', ['Ctrl', 'S'], ''], null, ['Close window', ['Alt', 'F4'], '']]))).join('')}</nav>`,
  },
  tabs: {
    group: 'round', name: 'Tabs', note: 'Open documents, with a key for a new one.', mark: '.vc-tabs', wide: true, xaml: () => '<vs:ChromeTabs ItemsSource="{Binding Documents}" ShowAdd="True"/>',
    draw: (a) => `<nav class="vc-tabs" role="tablist" aria-label="Documents">${a.tabs.map((n, i) => `<button class="vc-tab" type="button" role="tab" aria-selected="${bool(i === 0)}">${n}</button>`).join('')}</nav>${button('vc-add', g12('plus'), 'New tab')}`,
  },
  views: {
    group: 'round', name: 'View switcher', note: 'Two to five main pages of an app.', mark: '.vc-views', wide: true,
    xaml: (a) => `<vs:ViewSwitcher SelectedIndex="0">\n${a.views.map(([icon, n]) => `  <vs:ChromeKey Icon="${icon}" Text="${n}"/>`).join('\n')}\n</vs:ViewSwitcher>`,
    draw: (a) => `<div class="vc-views" role="tablist" aria-label="Views">${a.views.map(([icon, n], i) => `<button class="vc-view" type="button" role="tab" aria-selected="${bool(i === 0)}" aria-label="${n}" title="${n}">${g24(icon)}<span>${n}</span></button>`).join('')}</div>`,
  },
  find: {
    group: 'round', name: 'Command field', note: 'Opens the command palette, or searches.', mark: '.vc-find', wide: true, xaml: (a) => `<vs:CommandField Text="${a.find}" Hint="Ctrl K"/>`,
    options: { field: { label: 'A field to type in', at: false } },
    draw: (a, { field } = {}) => (field ? `<label class="vc-find">${g24('search')}<input type="search" placeholder="${a.find}" aria-label="Search"><kbd class="kbd">Ctrl K</kbd></label>`
      : button('vc-find', `${g24('search')}<span>${a.find}</span><kbd class="kbd">Ctrl K</kbd>`, 'Open the command palette')),
  },
  lock: {
    group: 'state', name: 'Read-only switch', note: 'Shows whether the document can be edited, and is the switch.', mark: '.vc-tk[aria-pressed]', wide: true, xaml: (a, { on }) => `<vs:LockSwitch${on ? ' IsEditing="True"' : ''}/>`,
    options: { on: { label: 'Editing', at: false } },
    draw: (a, { on } = {}) => button('vc-tk', `${g24('lock', 'vc-g-rest')}<span class="vc-g-rest">Read-only</span>${g24('unlock', 'vc-g-alt')}<span class="vc-g-alt">Editing</span>`, '', `title="Lock or unlock editing" aria-pressed="${bool(on)}"`),
  },
  wins: {
    group: 'state', name: 'Other windows', note: 'Counts the other windows of the app and brings one forward.', mark: '.vc-tk[aria-haspopup]', xaml: () => '<vs:WindowList/>',
    draw: (a) => opens(button('vc-tk', `${g24('window-stack')}<span class="vc-n">2</span>`, '2 other windows', POPUP),
      menu('Other windows', [[a.tabs[1], [], 'window'], [a.tabs.at(-1), [], 'window'], null, ['Bring all forward', [], 'window-stack']], 'at-end')),
  },
  loom: {
    group: 'state', name: 'Loom progress', note: 'Work in the background as nine squares that fill one after the other.', mark: '.vc-loom', xaml: (a, { value }) => `<vs:LoomProgress Value="${value}"/>`,
    options: { value: { label: 'Done', at: 62, min: 0, max: 100 } },
    draw: (a, { value = 62 } = {}) => `<span class="vc-loom" role="progressbar" aria-label="Exporting" aria-valuenow="${value}" aria-valuemin="0" aria-valuemax="100"><i style="--v:${value / 100}" aria-hidden="true">${'<b></b>'.repeat(9)}</i><span>${value}\u2009%</span></span>`,
  },
  alerts: {
    group: 'state', name: 'Alerts', note: 'A bell with a count.', mark: '[aria-label^=Alerts]', xaml: (a, { count }) => `<vs:AlertKey${count ? ` Count="${count}"` : ''}/>`,
    options: { count: { label: 'New', at: 3, min: 0, max: 12 } },
    draw: (a, { count = 3 } = {}) => button('vc-k', `${g24('bell')}${count ? `<span class="vc-n">${count}</span>` : ''}`, count ? `Alerts, ${count} new` : 'Alerts'),
  },
  acct: {
    group: 'state', name: 'Account', note: 'Who is signed in, as a square tile.', mark: '.vc-acct', xaml: () => '<vs:AccountKey Initials="CA"/>',
    draw: () => button('vc-k vc-acct', '<i>CA</i>', 'Account'),
  },
  panel: {
    group: 'state', name: 'Side panel', note: 'Shows and hides the side panel.', mark: '[data-vw-panel]', prop: ['ShowPanelKey', 'True'],
    draw: () => button('vc-k', g24('panel-left'), 'Side panel', 'data-vw-panel aria-pressed="true"'),
  },
  pin: { group: 'keys', key: true, name: 'Pin to top', note: 'Keeps the window above the others.', mark: '[data-act=pin]', prop: ['ShowPin', 'True'], options: { on: { label: 'Pinned', at: true } }, draw: (a, { on } = {}) => cap('pin', { on }) },
  full: { group: 'keys', key: true, name: 'Full screen', note: 'Fills the display, and shows the way back.', mark: '[data-act=full]', prop: ['ShowFullScreen', 'True'], draw: () => cap('full') },
  fold: { group: 'keys', key: true, name: 'Roll up', note: 'Folds the window to its bar.', mark: '[data-act=fold]', prop: ['ShowCollapse', 'True'], draw: () => cap('fold') },
  snap: { group: 'keys', key: true, name: 'Snap layouts', note: 'Places on the screen for this window.', mark: '[data-act=snap]', prop: ['ShowSnap', 'True'], draw: () => cap('snap') },
  foot: { group: 'frame', frame: 'foot', name: 'Status line', note: 'State on the left, facts on the right.', mark: '.vw-foot', content: (a) => `<vs:AppWindow.StatusBar>\n  <vs:StatusBar End="${a.facts}"><vs:Status Kind="Ok">${a.state}</vs:Status></vs:StatusBar>\n</vs:AppWindow.StatusBar>`,
    draw: (a) => foot(a.state, a.facts) },
  grip: { group: 'frame', frame: 'foot', name: 'Resize grip', note: 'A corner to pull, over the status line.', mark: '.vw-grip',
    draw: () => '<span class="vw-grip" data-edge="se" aria-hidden="true"><svg viewBox="0 0 12 12"><path d="M11 4L4 11M11 8L8 11"/></svg></span>' },
  crop: { group: 'frame', frame: 'head', name: 'Crop marks', note: 'Two carmine corners outside the frame.', mark: '.vw-crop', draw: () => '<span class="vw-crop" aria-hidden="true"></span>' },
};
export const foot = (left, right) => `<footer class="vw-foot"><span class="ok">${left}</span><span class="r">${right}</span></footer>`;

/** The keys of the window that a chrome has not by itself, in their order. */
export const KEYS = ['snap', 'pin', 'full', 'fold'];
export const withDefaults = (part, given) => Object.fromEntries(Object.entries(PARTS[part].options || {}).map(([name, o]) => [name, given?.[name] ?? o.at]));
