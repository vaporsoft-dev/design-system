// The chromes: seven windows, and how each lays out the same parts. A chrome is one entry of CHROMES. Its looks are
// .vw--<key> and .vc--<key> in css/src/70-chrome.css (web) and a record in platforms/xaml/shared/ChromeSkin.cs (apps).
import { DRAG, KEYS, PARTS, cap, icon, more, name, withDefaults } from './parts.js';

const caps = (inner, shape = '') => (inner ? `<div class="vc-ctl${shape && ` sv-${shape}`}">${inner}</div>` : '');
const group = (inner) => (inner ? `<div class="vc-g">${inner}</div>` : '');
const wrap = (tag, cls, inner, attrs = '') => (inner ? `<${tag} class="${cls}"${attrs}>${inner}</${tag}>` : '');
const REST = '<!--rest-->', PANEL = ' data-vw-side';

/*
 * name, system: how it is called and what it is for.   kanji: its sign on the page of AppWindow.
 * about: a sentence for the page of the chromes.   note: one for the page of AppWindow.
 * shows: the parts it has by itself.   app: another sample app than NFTY.
 * settings: what can be set on the window itself, as { name: { label, note, cls } }: a class for the frame, and xaml, the property of an AppWindow.
 * layout(b): all that stands in the frame. b.put('nav', 'path') draws those of the parts that are on, b.as('find', 'key') one in another form,
 *   and b.has('app') says whether one is on. b.bar(inner) is the title bar, which moves the window. b.keys('min', 'max', 'close') draws the keys of the
 *   window, with those that were added before them. b.rest() is what this chrome gives no place of its own, and the More key.
 *   b.body(false) is the page without its heading, for a chrome that shows the heading itself.
 */
export const CHROMES = {
  lines: {
    name: 'Lines', system: 'Linux, tiling and light desktops', kanji: '線',
    shows: ['pages', 'files', 'loom', 'path', 'lock', 'pin', 'alerts', 'acct', 'foot'],
    about: 'Every part is a box drawn with one line, and carries its name on that line. The box you are in turns to full ink. No title bar of its own.',
    note: 'Boxes drawn with one line, their names on the line, and a status line with the name of the app',
    settings: { tiled: { label: 'Tiled', note: 'A tiling desktop has keys for this: the window keys go', cls: 'vw--tiled', xaml: ['Keys', 'None'] } },
    layout(b) {
      let n = 0;
      const pane = (title, inner, cls = '') => (inner ? `<section class="pa sv-line${cls}"><div class="pa-h"><b>${n += 1}</b>${title}</div>${inner}</section>` : '');
      const side = pane('Pages', b.as('pages', 'side')) + pane('Open', b.as('files', 'side'), ' vw-grow') + pane('Export', b.as('loom', 'cells'));
      const foot = b.as('foot', 'lines', () => b.as('alerts', 'text') + b.as('acct', 'text'));
      const here = b.has('app') ? b.put('app') : name(b.app);
      return `${wrap('aside', 'vw-side', side, PANEL)}<section class="pa sv-line on vw-page">` +
        b.bar(`<span class="vc-on"><b>${n + 1}</b>${b.has('path') ? (b.has('app') ? here : '') + b.as('path', 'mono') : here}</span>${b.put('nav', 'id', 'menu')}${DRAG}${b.put('find')}${b.put('lock')}${b.rest()}${b.keys('min', 'max', 'close')}`) +
        `${b.body()}<div class="pa-n">${b.app.at}</div></section>${foot}`;
    },
  },
  bench: {
    name: 'Bench', system: 'Linux, GNOME', kanji: '台',
    shows: ['nav', 'path', 'pages', 'find', 'alerts', 'app', 'acct', 'pin', 'files', 'loom', 'lock', 'foot'],
    about: 'One calm bar with the pages in the middle, and the open files under it at full width. A single close key, and a small note in the corner of the page for what the app is doing.',
    note: 'One calm bar with the pages in the middle, open files at full width, and one close key',
    settings: { three: { label: 'Three window keys', note: 'Minimise and maximise beside close', keys: ['min', 'max', 'close'], xaml: ['Keys', 'All'] } },
    layout(b) {
      const files = b.as('files', 'fill'), foot = b.as('foot', 'float', () => b.put('loom', 'lock'));
      const start = b.as('nav', 'box') + (b.has('path') ? b.put('path') : name(b.app)) + b.put('id', 'menu');
      const middle = b.has('pages') ? b.put('pages') : '';
      return b.bar(`<div class="vc-start">${start}${DRAG}</div>${middle}<div class="vc-end">${DRAG}${b.as('find', 'key')}${b.put('alerts')}${b.has('foot') ? '' : b.put('loom', 'lock')}${b.put('wins', 'panel')}${b.as('app', 'key')}${b.put('acct')}${b.rest()}${b.keys(...(b.setting('three') || ['close']), { shape: 'box' })}</div>`) +
        `${files}<main class="vw-page">${b.body()}${foot}</main>`;
    },
  },
  tray: {
    name: 'Tray', system: 'Windows 11', kanji: '盤',
    shows: ['id', 'find', 'lock', 'pin', 'pages', 'alerts', 'acct', 'files', 'nav', 'path', 'loom', 'foot'],
    about: 'The frame is a tray, and the page is one sheet lying in it, with the open files as tabs on the sheet. Search has the middle of the bar, and the pages stand down the left with a short carmine mark.',
    note: 'The page is one sheet in a tray, with the open files as tabs on it and the pages down the left',
    settings: {},
    layout(b) {
      const side = b.as('pages', 'side') + '<span class="vw-grow"></span>' + wrap('div', 'sb', b.as('alerts', 'side') + b.as('acct', 'side'));
      const files = b.put('files'), row = b.put('nav', 'path') + DRAG + b.put('loom'), foot = b.put('foot');
      return b.bar(`${b.has('app') ? b.put('app') : name(b.app)}${b.put('id', 'menu')}${DRAG}${b.put('find')}${DRAG}${b.put('lock', 'wins', 'panel')}${b.rest()}${b.keys('min', 'max', 'close')}`) +
        `${side.includes('sb-i') ? `<aside class="vw-side"${PANEL}>${side}</aside>` : ''}<main class="vw-page">${wrap('div', 'vw-tabs', files)}${row === DRAG ? '' : `<div class="vw-row">${row}</div>`}${b.body()}${foot}</main>`;
    },
  },
  chamber: {
    name: 'Chamber', system: 'macOS', kanji: '室',
    shows: ['pin', 'panel', 'pages', 'files', 'loom', 'acct', 'alerts', 'nav', 'lock', 'wins', 'find'],
    about: 'The side panel floats inside the window with space all round it, and holds the window keys, the pages, the open files, the export and you. The keys are three small squares that show their sign when you point at them.',
    note: 'A side panel that floats inside the window, with three small squares for the window keys',
    settings: {},
    layout(b) {
      const files = b.as('files', 'side'), who = b.as('acct', 'side') + b.put('alerts'), work = b.as('loom', 'bar'), pages = b.as('pages', 'side');
      const lead = b.bar(`${b.keys('close', 'min', 'max', { shape: 'dot', bare: true })}${DRAG}${b.added()}${b.put('panel')}`, 'vc-lead');
      const tools = b.as('lock', 'key') + b.put('wins') + b.as('app', 'key');
      return `<aside class="vw-side"${PANEL}>${lead}${pages}${files && `<div class="sb-h">Open</div>${files}`}<span class="vw-grow"></span>${wrap('div', 'vw-work', work + wrap('div', 'vw-who', who))}</aside>` +
        `<main class="vw-page">${b.bar(`${b.as('nav', 'box')}<div class="vc-mid">${b.title()}</div>${b.put('path', 'id', 'menu')}${DRAG}${wrap('div', 'bgroup sv-bar', tools)}${b.rest()}${b.put('find')}`)}${b.body(false)}${b.put('foot')}</main>`;
    },
  },
  rack: {
    name: 'Rack', system: 'Unity side bar', kanji: '架',
    shows: ['menu', 'loom', 'alerts', 'pin', 'acct', 'find', 'pages', 'files', 'nav', 'path', 'lock', 'foot'],
    about: 'A thin panel across the top with the window keys on the left and the menus beside them, and a launcher under it, flush with the edge. The edge of a place shows its open windows: one mark each.',
    note: 'A launcher flush with the left edge, whose own edge shows the open windows, under a thin panel',
    settings: { wide: { label: 'Launcher with names', note: 'The same launcher, 200 px wide', cls: 'vw--wide', xaml: ['IsLauncherWide', 'True'] } },
    layout(b) {
      const pages = b.as('pages', 'edge'), files = b.as('files', 'edge');
      const side = b.as('find', 'side') + pages + (pages && files && '<hr class="vw-line">') + files + (pages && `<span class="vw-grow"></span><div class="sb sv-edge"><a class="sb-i" href="#" title="Settings">${icon('settings')}<span>Settings</span></a></div>`);
      const row = b.put('nav') + b.as('path', 'mono') + DRAG + b.put('lock'), foot = b.put('foot'), keys = b.keys('close', 'min', 'max', { bare: true });
      return b.bar(`${keys}${b.has('app') ? b.put('app') : name(b.app)}${b.put('id', 'menu')}${DRAG}${b.put('loom', 'alerts', 'wins', 'panel')}${b.rest()}${b.added()}${b.put('acct')}`) +
        `${wrap('aside', 'vw-side', side, PANEL)}<main class="vw-page">${row === DRAG ? '' : `<div class="vw-row">${row}</div>`}${b.body()}${foot}</main>`;
    },
  },
  section: {
    name: 'Section', system: 'our own', kanji: '章',
    shows: ['id', 'find', 'alerts', 'lock', 'acct', 'pin', 'pages', 'files', 'loom', 'foot'],
    about: 'The window opens like a section of vaporsoft.dev: the kanji, a big plain title and one ink line under it. The pages are the numbered pager on the right. The heading folds into the top line when you scroll.',
    note: 'Opens like a section of vaporsoft.dev: kanji, a big title, and the pages as a numbered pager',
    settings: { scrolled: { label: 'Scrolled', note: 'The heading folds into the top line', cls: 'is-scrolled' } },
    layout(b) {
      const [title, note] = b.app.title, first = b.app.pages[0][1];
      const pager = b.as('pages', 'pager'), files = b.as('files', 'side');
      const work = b.as('loom', 'line'), facts = b.as('foot', 'facts', () => work) || wrap('div', 'vw-facts', work);
      return b.bar(`${b.has('app') ? b.put('app') : name(b.app, 'display')}${b.put('id')}<span class="vc-t">${title}</span>${b.put('nav', 'path', 'menu')}${DRAG}${b.as('find', 'key')}${b.put('alerts')}${b.as('lock', 'key')}${b.put('wins', 'panel', 'acct')}${b.rest()}${b.keys('min', 'max', 'close')}`) +
        `<div class="vw-head"><div class="sh"><b class="jp" lang="ja" aria-hidden="true">${b.app.kanji}</b><span class="lab"><b>01</b> ${first}</span><h2>${title}</h2><p>${note}</p></div>${facts}</div>` +
        `<main class="vw-page">${b.body(false)}</main>${wrap('aside', 'vw-side', pager + (files && `<span class="vw-grow"></span><span class="lab">Open</span>${files}`), PANEL)}`;
    },
  },
  slide: {
    name: 'Slide', system: 'our own', kanji: '標',
    shows: ['id', 'path', 'pin', 'nav', 'pages', 'files', 'loom', 'find', 'lock', 'alerts', 'acct', 'crop'],
    about: 'The page is a slide under the microscope: four crop marks round it, and one instrument bar floating at the bottom with every control on it. The bar steps back to a line when you stop moving.',
    note: 'The page between four crop marks, and one instrument bar with every control on it',
    settings: { idle: { label: 'Bar at rest', note: 'The bar steps back to a line until the pointer moves', cls: 'is-idle' } },
    layout(b) {
      const tools = b.as('find', 'key') + b.as('lock', 'key') + b.put('alerts', 'acct');
      const groups = [b.put('nav'), b.as('pages', 'plate'), b.as('files', 'pics'), b.put('loom'), tools].map((g) => wrap('div', 'tg', g)).join(''), crop = b.put('crop'), foot = b.put('foot');
      return b.bar(`${b.has('app') ? b.put('app') : name(b.app)}${b.put('id', 'menu')}${DRAG}${b.as('path', 'mono')}${DRAG}${b.put('wins', 'panel')}${b.rest()}${b.keys('min', 'max', 'close')}`) +
        `<main class="vw-page">${crop}${b.body(false)}${groups && `<div class="tbar sv-float" role="toolbar" aria-label="Tools">${groups}${b.fit ? more() : ''}</div>`}</main>${foot}`;
    },
  },
};

/** What a layout asks for, for one window. */
function parts(chrome, on, app, { set = {}, fit = true, body = '', settings = [] } = {}) {
  const all = new Set(on), left = new Set(Object.keys(PARTS).filter((p) => all.has(p) && !PARTS[p].key && PARTS[p].group !== 'frame')), own = CHROMES[chrome];
  // A part that holds others, like a status line with the alerts in it, gets them from a function, so they stand where they are when it is off.
  const draw = (p, as, inner) => { left.delete(p); return PARTS[p].draw(app, { ...withDefaults(p, set[p]), ...(inner && { inner: inner() }) }, as); };
  const added = () => KEYS.filter((k) => all.has(k)).map((k) => draw(k)).join('');
  const put = (...names) => names.filter((n) => all.has(n)).map((n) => draw(n)).join('');
  return {
    app, fit, put, added: () => caps(added()),
    has: (n) => all.has(n),
    as: (n, form, inner) => (all.has(n) ? draw(n, form, inner) : ''),
    bar: (inner, cls = '') => `<header class="vc vc--${chrome}${cls && ` ${cls}`}">${inner}</header>`,
    keys: (...names) => {
      const { shape = '', bare = false } = typeof names.at(-1) === 'object' ? names.pop() : {}, inner = names.map((k) => cap(k)).join('');
      return shape && !bare ? caps(added()) + caps(inner, shape) : caps((bare ? '' : added()) + inner, shape);
    },
    rest: () => REST, fill: (html) => html.replace(REST, () => put(...left) + (fit ? more() : '')).replaceAll(DRAG + DRAG, DRAG), // what is left is known when all else has its place
    title: () => { const [title, note] = app.title; return `<b class="vc-t">${title}</b><small class="vc-s">${note}</small>`; },
    setting: (n) => settings.includes(n) && own.settings[n]?.keys,
    body: (head = true) => `<div class="vw-body">${typeof body === 'function' ? body(head) : body}</div>`,
  };
}

/** Only the title bar of a chrome, for a frame of your own: the name, a second text, and the keys of the window. */
export const bar = (chrome, app, { sub = '', id = false } = {}) => `<header class="vc vc--${chrome}">${name(app, chrome === 'section' ? 'display' : '')}${sub && `<span class="vc-s">${sub}</span>`}${id ? PARTS.id.draw(app) : ''}${DRAG}${caps(['min', 'max', 'close'].map((k) => cap(k)).join(''))}</header>`;

/** The states a window can be in, as the classes of its frame. */
export const STATES = {
  un: ['Not in use', 'All of its marks go grey'],
  'is-small': ['Small', 'The small form, which a window takes below 560 px'],
  'is-max': ['Maximised', 'Restore glyph; edges and grip switch off'],
  'is-full': ['Full screen', 'No border; maximise hides; exit glyph'],
  'is-min': ['Rolled up', 'Only the bar stays'],
  'is-dragging': ['Moving', 'Lifted while the bar is dragged'],
  'no-side': ['Side panel folded', 'The side panel is away'],
};

const EDGES = ['n', 'ne', 'e', 'se', 's', 'sw', 'w', 'nw'].map((e) => `<i data-edge="${e}"></i>`).join('');

/** A window. body is the page, or a function that gets false when the chrome shows the heading itself. edges is 'on', or 'show' to hatch them. settings are names of the settings of the chrome. */
export function win(chrome, on, app, { body = app.body, cls = '', attrs = '', edges = '', set, settings = [], fit } = {}) {
  const own = CHROMES[chrome], b = parts(chrome, on, app, { set, fit, body, settings }), inner = b.fill(own.layout(b)), marks = settings.map((s) => own.settings[s]?.cls);
  const frame = ['crop', 'grip'].filter((p) => on.includes(p) && !inner.includes(PARTS[p].mark.slice(1))).map((p) => b.put(p)).join('');
  const foot = on.includes('foot') && !inner.includes('aria-label="Status"') ? b.put('foot') : '';
  return `<div class="${['vw', `vw--${chrome}`, ...marks, cls].filter(Boolean).join(' ')}"${attrs}>${inner}${foot}${frame}${edges ? `<div class="vw-edges${edges === 'show' ? ' show' : ''}" aria-hidden="true">${EDGES}</div>` : ''}</div>`;
}

const indent = (inner, by) => inner.split('\n').map((l) => ' '.repeat(by) + l).join('\n');

/** The same window for Avalonia, WPF and WinUI 3. */
export function xaml(chrome, on, app, { set = {}, states = [], settings = [] } = {}) {
  const used = Object.entries(PARTS).filter(([p]) => on.includes(p)), given = (p) => withDefaults(p, set[p]);
  const attrs = [['Title', app.name], ['Subtitle', app.title[0]], ['Note', app.title[1]], ['Mark', app.kanji], ['Look', CHROMES[chrome].name], ...settings.flatMap((s) => (CHROMES[chrome].settings[s]?.xaml ? [CHROMES[chrome].settings[s].xaml] : [])), ...used.filter(([, p]) => p.prop).map(([, p]) => p.prop), ...(states.includes('no-side') ? [['IsSidebarOpen', 'False']] : [])];
  const tools = used.filter(([, p]) => p.xaml).map(([n, p]) => p.xaml(app, given(n)));
  const inner = [tools.length && `<vs:AppWindow.Tools>\n${indent(tools.join('\n'), 2)}\n</vs:AppWindow.Tools>`, ...used.filter(([, p]) => p.content).map(([, p]) => p.content(app)), '<!-- the page -->'].filter(Boolean);
  const none = used.filter(([, p]) => !p.xaml && !p.prop && !p.content).map(([, p]) => p.name);
  return `<vs:AppWindow ${attrs.map(([k, v]) => `${k}="${v}"`).join(' ')}>\n${indent(inner.join('\n'), 2)}\n</vs:AppWindow>${none.length ? `\n<!-- An AppWindow has no: ${none.join(', ')}. -->` : ''}`;
}
