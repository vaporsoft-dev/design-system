// The chromes: where each part goes, and how a whole window is put together. A chrome is one entry of CHROMES, and its
// looks are the variables of .vc--<key> in css/src/70-chrome.css (web) and a record in platforms/xaml/shared/ChromeSkin.cs (apps).
import { DRAG, KEYS, PARTS, cap, more, seal, sub, text, withDefaults } from './parts.js';

const caps = (inner) => `<div class="vc-ctl">${inner}</div>`;
const group = (inner) => (inner ? `<div class="vc-g">${inner}</div>` : '');

/*
 * name, system: how it is called and what it is for.   app: the sample app that shows it, from samples.js.   kanji: its sign on the page of AppWindow.
 * about, note: a sentence for the page of the chromes, and one for the page of AppWindow.
 * shows: the parts it has on those pages.
 * bar(b): the bar. b.put('nav', 'app') draws those of the parts that are on, b.has('app') says whether one is. b.keys('min', 'max', 'close') draws the
 *   keys of the window, with those that were added before them. b.end() is what stands at the end of every bar: the parts that this chrome
 *   gives no place of its own, and the More key.
 * frame: a class for the frame.
 */
export const CHROMES = {
  plate: {
    name: 'Plate', system: 'Windows', app: 'nfty', kanji: '窓', shows: ['nav', 'path', 'lock', 'wins', 'full', 'foot', 'grip'],
    about: 'Cells split by hairlines, like a spec chip. The mark sits flush in the corner, and one carmine line closes the frame of the window in use.',
    note: 'NFTY · cells split by hairlines, the mark in the corner, a carmine line round the window in use',
    bar: (b) => b.header(b.title() + b.put('nav') + (b.has('path') ? b.put('path') : sub(b.app)) + b.put('id', 'menu', 'tabs') + b.middle('views') + b.middle('find') + DRAG + b.put('loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + b.end() + b.keys('min', 'max', 'close')),
  },
  shoji: {
    name: 'Shoji', system: 'macOS', app: 'kata', kanji: '林', shows: ['panel', 'nav', 'find', 'alerts'],
    about: 'Two screens side by side: the side panel runs up through the bar. Its three lights differ by shape as well as colour.',
    note: 'Kata · the side panel runs up through the bar and holds three square lights',
    bar: (b) => b.header(`<div class="vc-lead">${caps(['close', 'min', 'max'].map((k) => cap(k)).join(''))}${DRAG}${b.put('panel')}</div>` + b.put('nav') + (b.has('app') ? b.put('app') + sub(b.app) : `<span class="vc-mid">${text(b.app)}${sub(b.app)}</span>`) +
      b.put('path', 'id', 'menu', 'tabs') + DRAG + (b.has('views') ? b.put('views') + DRAG : '') + b.put('loom', 'lock', 'find') + group(b.put('wins', 'alerts', 'acct')) + b.end() + b.keys()),
  },
  perch: {
    name: 'Perch', system: 'Linux', app: 'crispr', kanji: '鳥', shows: ['nav', 'app', 'views', 'alerts', 'foot'],
    about: 'One tall header with no line under it. The pages of the app stand in the middle with the carmine line under the one you are on.',
    note: 'CRISPR · one tall header, the pages of the app in the middle, Close the one solid plate',
    bar: (b) => b.header((b.has('app') ? '' : seal(b.app.kanji)) + b.put('nav', 'app', 'path', 'id', 'menu', 'tabs') + DRAG + (b.has('views') ? b.put('views') : `<span class="vc-mid">${text(b.app)}${sub(b.app)}</span>`) + DRAG +
      b.put('find', 'loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + b.end() + b.keys('min', 'max', 'close')),
  },
  selvedge: {
    name: 'Selvedge', system: 'our own', app: 'akira', kanji: '織', shows: ['app', 'views', 'id', 'loom', 'pin', 'foot'],
    about: 'The window is the logo: a dark spine with the carmine bar, and a small carmine square at the top right.',
    note: 'Akira · a dark spine with the carmine bar, the name, the pages and the work under way',
    spine: ['app', 'views', 'loom', 'alerts', 'acct', 'panel'], // these stand in the dark column
    bar: (b) => `<div class="vc vc--spine">${b.has('app') ? b.put('app') : seal(b.app.kanji)}<span class="vc-nm" aria-hidden="true"><span>${b.app.name}</span></span>${b.put('views')}${DRAG}${b.put('loom', 'alerts', 'panel', 'acct')}</div>` +
      b.header(b.put('nav') + (b.has('path') ? b.put('path') : `<span class="vc-s"><small>Doc</small>${b.app.sub}</span>`) + b.put('id', 'menu', 'tabs') + b.middle('find') + DRAG + b.put('lock', 'wins') + b.end() + b.keys('min', 'max', 'close')),
  },
  studio: {
    name: 'Studio', system: 'our own', app: 'akira', kanji: '仮想', frame: 'vw--studio', shows: ['id', 'tabs', 'pin', 'crop', 'foot'],
    about: 'Ink in both themes, display type and a carmine hairline. The signature of the Vaporsoft apps.',
    note: 'Akira · the house style: ink bar in both themes, plate id, tabs in the bar, crop marks',
    bar: (b) => b.header(b.title() + b.put('nav') + (b.has('path') ? b.put('path') : b.has('id') ? '' : sub(b.app)) + b.put('id', 'menu', 'tabs') + b.middle('views') + b.middle('find') + DRAG + b.put('loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + b.end() + b.keys('min', 'max', 'close')),
  },
  tool: {
    name: 'Tool', system: 'palettes', app: 'tool', kanji: '具', frame: 'vw--tool', shows: ['fold'],
    about: 'A small palette with a grip. It folds to its bar.',
    note: 'NFTY inspector · 26 px bar, grip, collapse and close, dashed when floating',
    bar: (b) => b.header('<span class="vc-grip" aria-hidden="true"></span>' + (b.has('app') ? b.put('app') : text(b.app)) + b.put('nav', 'path', 'id', 'menu', 'tabs') + b.middle('views') + b.middle('find') + DRAG + b.put('loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + b.end() + b.keys('close')),
  },
};

/** The bar of a chrome. parts are the names of the parts it has, and set what their options are: { lock: { on: true } }. */
export function bar(chrome, parts, app, { set = {}, fit = true } = {}) {
  const all = new Set(parts), left = new Set(parts.filter((p) => PARTS[p].draw && !PARTS[p].key && !PARTS[p].frame));
  const draw = (p) => { left.delete(p); return PARTS[p].draw(app, withDefaults(p, set[p])); };
  const put = (...names) => names.filter((n) => all.has(n)).map(draw).join('');
  return CHROMES[chrome].bar({
    app, put, has: (n) => all.has(n),
    header: (inner) => `<header class="vc vc--${chrome}">${inner}</header>`,
    title: () => (all.has('app') ? put('app') : seal(app.kanji) + text(app)),
    middle: (n) => (all.has(n) ? DRAG + put(n) : ''),
    keys: (...own) => { const inner = KEYS.filter((k) => all.has(k)).map(draw).join('') + own.map((k) => cap(k)).join(''); return inner && caps(inner); },
    end: () => put(...left) + (fit ? more() : ''),
  });
}

/** The states a window can be in, as the classes of its frame. */
export const STATES = {
  un: ['Not in use', 'Bar drops to the page ground, glyphs to mute'],
  'is-max': ['Maximised', 'Restore glyph; edges and grip switch off'],
  'is-full': ['Full screen', 'No border; maximise hides; exit glyph'],
  'is-min': ['Rolled up', 'Only the bar stays'],
  'is-dragging': ['Moving', 'Lifted while the bar is dragged'],
  'no-side': ['Side panel folded', 'The side panel is away'],
};

const EDGES = ['n', 'ne', 'e', 'se', 's', 'sw', 'w', 'nw'].map((e) => `<i data-edge="${e}"></i>`).join('');

/** A window. edges is 'on', or 'show' to hatch them. foot draws another status line. */
export function win(chrome, parts, app, { body = '', side = '', cls = '', attrs = '', edges = '', foot, set, fit } = {}) {
  const round = (where) => Object.keys(PARTS).filter((p) => PARTS[p].frame === where && parts.includes(p)).map((p) => PARTS[p].draw(app, withDefaults(p, set?.[p]))).join('');
  return `<div class="${['vw', CHROMES[chrome].frame, cls].filter(Boolean).join(' ')}"${attrs}>${round('head')}${bar(chrome, parts, app, { set, fit })}` +
    `<div class="vw-body">${side.replace('class="vb-side"', 'class="vb-side" data-vw-side')}${body}</div>${foot ?? ''}${round('foot')}${edges ? `<div class="vw-edges${edges === 'show' ? ' show' : ''}" aria-hidden="true">${EDGES}</div>` : ''}</div>`;
}

const indent = (inner, by) => inner.split('\n').map((l) => ' '.repeat(by) + l).join('\n');

/** The same window for Avalonia, WPF and WinUI 3. */
export function xaml(chrome, parts, app, { set = {}, side = false, states = [] } = {}) {
  const on = Object.entries(PARTS).filter(([p]) => parts.includes(p)), given = (p) => withDefaults(p, set[p]);
  const attrs = [['Title', app.name], ...(app.sub ? [['Subtitle', app.sub]] : []), ['Mark', app.kanji], ['Look', CHROMES[chrome].name], ...on.filter(([, p]) => p.prop).map(([, p]) => p.prop), ...(side && states.includes('no-side') ? [['IsSidebarOpen', 'False']] : [])];
  const tools = on.filter(([, p]) => p.xaml).map(([name, p]) => p.xaml(app, given(name)));
  const inner = [tools.length && `<vs:AppWindow.Tools>\n${indent(tools.join('\n'), 2)}\n</vs:AppWindow.Tools>`,
    side && '<vs:AppWindow.Sidebar>\n  <vs:Sidebar ItemsSource="{Binding Pages}"/>\n</vs:AppWindow.Sidebar>', ...on.filter(([, p]) => p.content).map(([, p]) => p.content(app)), '<!-- the page -->'].filter(Boolean);
  const none = on.filter(([, p]) => !p.xaml && !p.prop && !p.content).map(([, p]) => p.name);
  return `<vs:AppWindow ${attrs.map(([k, v]) => `${k}="${v}"`).join(' ')}>\n${indent(inner.join('\n'), 2)}\n</vs:AppWindow>${none.length ? `\n<!-- An AppWindow has no: ${none.join(', ')}. -->` : ''}`;
}
