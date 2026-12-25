// Window explorer: every chrome with any of the parts, in every state and at any width, and the code for it.
// All windows are around the same app. It knows no chrome, part, option, setting or state by name: it draws its controls from the lists in scripts/windows, which
// also draw the pages of WindowChrome and ChromeParts. So what is added or changed there is here as well.
import { CHROMES, STATES, win, xaml } from '../scripts/windows/chromes.js';
import { GROUPS, PARTS, useGlyphs, withDefaults } from '../scripts/windows/parts.js';
import { APPS } from '../scripts/windows/samples.js';
import { formatHtml } from '../scripts/format-html.mjs';

const ALL = 'all', WIDTHS = [360, 640, 960, 1160, 1400];
const start = (chrome) => ({ chrome, theme: 'light', app: Object.keys(APPS)[0], parts: null, set: {}, settings: {}, states: [], width: 1160, code: 'html' });
let state; // it stays when Storybook draws the page again. parts is null while each window has its own.

const el = (tag, props = {}, ...children) => {
  const node = document.createElement(tag);
  for (const [name, value] of Object.entries(props)) if (name in node && name !== 'list') node[name] = value; else node.setAttribute(name, value);
  node.append(...children);
  return node;
};

/** Puts the explorer in an element. glyphs is scripts/windows/glyphs.json. */
export function mountExplorer(host, glyphs, { theme } = {}) {
  useGlyphs((name) => { if (!(name in glyphs)) throw new Error(`scripts/windows/glyphs.json has no ${name}: run npm run windows`); return glyphs[name]; });
  state ??= { ...start(Object.keys(CHROMES)[0]), ...(theme && { theme }) };

  // ---------- controls ----------

  /** Buttons of which one is on. */
  const choice = (label, options, now, pick) => {
    const box = el('div', { className: 'vwx-seg', role: 'radiogroup', ariaLabel: label });
    const mark = () => { for (const b of box.children) { b.setAttribute('aria-checked', String(b.dataset.value === String(now()))); b.tabIndex = b.getAttribute('aria-checked') === 'true' ? 0 : -1; } };
    for (const [value, name] of options) box.append(el('button', { type: 'button', role: 'radio', 'data-value': value, onclick: () => { pick(value); update(); } }, name));
    box.addEventListener('keydown', (e) => {
      const by = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key], all = [...box.children];
      if (!by) return;
      e.preventDefault();
      const to = all[(all.indexOf(document.activeElement) + by + all.length) % all.length];
      to.click(); to.focus();
    });
    marks.push(mark);
    return box;
  };
  const check = (label, note, on, turn) => {
    const input = el('input', { type: 'checkbox', onchange: () => { turn(input.checked); update(); } });
    marks.push(() => { input.checked = on(); });
    return el('label', { className: 'vwx-check', title: note }, input, el('span', {}, label));
  };
  const range = (label, { min, max, step = 1 }, now, pick, unit = '') => {
    const input = el('input', { type: 'range', min, max, step, oninput: () => { pick(+input.value); update(); } }), out = el('output');
    marks.push(() => { input.value = now(); out.textContent = `${now()}${unit}`; });
    return el('label', { className: 'vwx-range' }, el('span', {}, label), input, out);
  };
  const marks = []; // each shows the state in one control
  let last = '';
  const turn = (list, name, on) => (on ? [...list.filter((n) => n !== name), name] : list.filter((n) => n !== name));

  /** The settings of a part, while it is on. */
  const options = (name, part) => {
    if (!part.options) return [];
    const now = (o) => withDefaults(name, state.set[name])[o], put = (o, value) => { state.set = { ...state.set, [name]: { ...state.set[name], [o]: value } }; };
    const box = el('div', { className: 'vwx-options' }, ...Object.entries(part.options).map(([o, def]) => (typeof def.at === 'number'
      ? range(def.label, def, () => now(o), (v) => put(o, v)) : check(def.label, '', () => now(o), (v) => put(o, v)))));
    marks.push(() => { box.hidden = !parts().includes(name); });
    return [box];
  };
  /** What can be set on the window itself: shown while that window is. */
  const own = (chrome, { name, settings }) => {
    const chosen = () => state.settings[chrome] || [], box = field(name, ...Object.entries(settings).map(([key, { label, note }]) => check(label, note, () => chosen().includes(key), (on) => { state.settings = { ...state.settings, [chrome]: turn(chosen(), key, on) }; })));
    marks.push(() => { box.hidden = !Object.keys(settings).length || (state.chrome !== chrome && state.chrome !== ALL); });
    return box;
  };
  const field = (title, ...inner) => el('fieldset', {}, el('legend', {}, title), ...inner);
  const act = (label, run) => el('button', { type: 'button', className: 'vwx-btn', onclick: () => { run(); update(); } }, label);

  const app = el('select', { ariaLabel: 'App', onchange: () => { state.app = app.value; update(); } }, ...Object.entries(APPS).map(([key, a]) => el('option', { value: key }, a.name)));
  marks.push(() => { app.value = state.app; });
  const count = el('span', { className: 'vwx-count' });
  const partsOf = (chrome) => state.parts || CHROMES[chrome].shows, parts = () => partsOf(first());
  const first = () => (state.chrome === ALL ? Object.keys(CHROMES)[0] : state.chrome);
  const panel = el('form', { className: 'vwx-panel', onsubmit: (e) => e.preventDefault() },
    el('div', { className: 'vwx-row' }, el('b', {}, 'Parts'), count, act('All', () => { state.parts = Object.keys(PARTS); }), act('None', () => { state.parts = []; }), act('Its own', () => { state.parts = null; })),
    ...Object.entries(CHROMES).map(([key, c]) => own(key, c)),
    ...Object.entries(GROUPS).map(([key, [, title]]) => field(title, ...Object.entries(PARTS).filter(([, p]) => p.group === key).flatMap(([name, p]) =>
      [check(p.name, p.note, () => parts().includes(name), (on) => { state.parts = turn(parts(), name, on); }), ...options(name, p)]))),
    field('State', ...Object.entries(STATES).map(([name, [title, note]]) => check(title, note, () => state.states.includes(name), (on) => { state.states = turn(state.states, name, on); }))),
    field('App', app));

  const bar = el('div', { className: 'vwx-bar' },
    choice('Window', [...Object.entries(CHROMES).map(([key, c]) => [key, c.name]), [ALL, 'Compare']], () => state.chrome, (v) => { state.chrome = v; }),
    choice('Theme', [['light', 'Light'], ['dark', 'Dark'], ['both', 'Both']], () => state.theme, (v) => { state.theme = v; }),
    range('Width', { min: 260, max: WIDTHS.at(-1), step: 10 }, () => state.width, (v) => { state.width = v; }, ' px'),
    choice('Widths', WIDTHS.map((w) => [w, String(w)]), () => state.width, (v) => { state.width = v; }),
    act('Start again', () => { state = { ...start(first()), theme: state.theme }; last = ''; }));

  // ---------- the windows ----------

  const stage = el('div', { className: 'vwx-stage' }), pre = el('pre', { tabIndex: 0 });
  const copy = el('button', { type: 'button', className: 'vwx-btn', onclick: async () => {
    try { await navigator.clipboard.writeText(pre.textContent); copy.textContent = 'Copied'; } catch { copy.textContent = 'Select the code to copy it'; }
    setTimeout(() => { copy.textContent = 'Copy'; }, 1600);
  } }, 'Copy');
  const code = el('section', { className: 'vwx-code' }, el('div', { className: 'vwx-row' },
    choice('Code', [['html', 'HTML'], ['xaml', 'Avalonia, WPF, WinUI 3']], () => state.code, (v) => { state.code = v; }), copy), pre);

  const draw = (chrome) => {
    const c = CHROMES[chrome], a = APPS[state.app], small = state.states.includes('is-small') ? ' data-vw-small' : '';
    return {
      title: `${c.name} · ${c.system}`,
      html: win(chrome, partsOf(chrome), a, { set: state.set, settings: state.settings[chrome], cls: state.states.join(' '), edges: 'on', attrs: ` data-vw-resize${small}` }),
      xaml: xaml(chrome, partsOf(chrome), a, { set: state.set, states: state.states, settings: state.settings[chrome] }),
    };
  };

  function update() {
    for (const mark of marks) mark();
    count.textContent = `${parts().length}/${Object.keys(PARTS).length}`;
    const shown = (state.chrome === ALL ? Object.keys(CHROMES) : [state.chrome]).map(draw), themes = state.theme === 'both' ? ['light', 'dark'] : [state.theme];
    pre.textContent = shown.map((s) => (shown.length > 1 ? `<!-- ${s.title} -->\n` : '') + (state.code === 'html' ? formatHtml(s.html) : s.xaml)).join('\n\n');
    // The windows are drawn again only when they change, so a menu that is open stays open while the width moves.
    const html = themes.map((t) => `<div class="vwx-pane" data-theme="${t}">${shown.map((s) => `<figure><figcaption>${s.title}</figcaption><div class="vwx-w">${s.html}</div></figure>`).join('')}</div>`).join('');
    if (html !== last) { stage.innerHTML = html; last = html; }
    for (const w of stage.querySelectorAll('.vwx-w')) { w.style.width = `${state.width}px`; w.firstElementChild.style.width = ''; }
  }

  host.replaceChildren(el('div', { className: 'vwx' }, bar, panel, el('div', { className: 'vwx-main' }, stage, code)));
  update();
}
