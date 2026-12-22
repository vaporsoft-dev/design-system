// The component viewer: one page per component with a bar on top and four
// views, chosen in the bar and remembered across components:
//   Design: the component on its own, filling the screen;
//   Split:  the component with its code beside it (drag the edge to resize);
//   Code:   the code alone;
//   Notes:  how to use it.
// Zoom sits in the bar too, starts a little in on wide screens, and is also
// remembered. Plain DOM, no dependencies.
import { card, runScripts } from './card.js';
import './viewer.css';

const VIEWS = [['design', 'Design'], ['split', 'Split'], ['code', 'Code'], ['notes', 'Notes']];
const ZOOMS = [50, 67, 75, 90, 100, 110, 125, 150, 175, 200];
const store = {
  get: (k, d) => { try { return localStorage.getItem(k) ?? d; } catch { return d; } },
  set: (k, v) => { try { localStorage.setItem(k, v); } catch { /* private mode */ } },
};
const el = (tag, cls, text) => {
  const n = document.createElement(tag);
  if (cls) n.className = cls;
  if (text != null) n.textContent = text;
  return n;
};
const autoZoom = () => (window.innerWidth >= 1600 ? 125 : window.innerWidth >= 1200 ? 110 : 100);

// Colours tags, attribute names, values and comments. Code longer than
// COLOUR_UNDER stays plain text, which renders at once at any length.
const COLOUR_UNDER = 20000;
const esc = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
function highlight(code) {
  return code.replace(/<!--[\s\S]*?-->|<\/?[a-zA-Z][^>]*>|[^<]+|</g, (part) => {
    if (part.startsWith('<!--')) return `<span class="c">${esc(part)}</span>`;
    if (!/^<\/?[a-zA-Z]/.test(part)) return esc(part);
    const m = part.match(/^(<\/?)([a-zA-Z][\w:-]*)([\s\S]*?)(\/?>)$/);
    if (!m) return esc(part);
    const attrs = esc(m[3]).replace(/([\w:@.-]+)(=)("[^"]*"|'[^']*')?/g,
      (all, name, eq, val) => `<span class="a">${name}</span>${eq}${val ? `<span class="s">${val}</span>` : ''}`);
    return `<span class="p">${esc(m[1])}</span><span class="t">${m[2]}</span>${attrs}<span class="p">${esc(m[4])}</span>`;
  });
}

export function viewer({ html, code, notes, meta }, context) {
  const theme = context?.globals?.theme || 'light';
  document.documentElement.setAttribute('data-theme', theme === 'both' ? 'light' : theme);

  const root = el('div', 'vsv');
  let view = store.get('vs-view', 'design');
  if (!VIEWS.some(([v]) => v === view)) view = 'design';
  root.dataset.view = view;

  // Bar: name, views, zoom, copy.
  const bar = el('header', 'vsv-bar');
  const name = el('div', 'vsv-name');
  if (meta.id) name.append(el('span', 'vsv-id', meta.id));
  name.append(el('h1', null, meta.title));
  if (meta.subtitle) name.append(el('p', null, meta.subtitle));

  const tabs = el('div', 'vsv-seg vsv-views');
  tabs.setAttribute('role', 'tablist');
  tabs.setAttribute('aria-label', 'View');
  for (const [v, label] of VIEWS) {
    const b = el('button', null, label);
    b.type = 'button';
    b.setAttribute('role', 'tab');
    b.dataset.v = v;
    tabs.append(b);
  }

  const zoomBox = el('div', 'vsv-seg vsv-zoom');
  zoomBox.setAttribute('aria-label', 'Zoom');
  const out = el('button', null, '−');
  out.type = 'button';
  out.setAttribute('aria-label', 'Zoom out');
  const level = el('button', 'vsv-level');
  level.type = 'button';
  level.title = 'Back to 100%';
  const inn = el('button', null, '+');
  inn.type = 'button';
  inn.setAttribute('aria-label', 'Zoom in');
  const fit = el('button', null, 'Fit');
  fit.type = 'button';
  fit.title = 'Fit the width of the screen';
  zoomBox.append(out, level, inn, fit);

  const copy = el('button', 'vsv-btn p', 'Copy code');
  copy.type = 'button';
  const open = el('a', 'vsv-btn', 'Open alone');
  open.href = `iframe.html?id=${encodeURIComponent(context.id)}&viewMode=story`;
  open.target = '_blank';
  open.rel = 'noopener';
  open.title = 'Open this component on its own in a new tab';

  const tools = el('div', 'vsv-tools');
  tools.append(zoomBox, copy, open);
  bar.append(name, tabs, tools);

  // Body: stage, split edge, code, notes.
  const body = el('div', 'vsv-body');
  const stage = el('section', 'vsv-stage');
  stage.setAttribute('aria-label', 'Design');
  const zoomer = el('div', 'vsv-zoomer');
  if (theme === 'both') {
    const grid = el('div', 'vs-both');
    for (const t of ['light', 'dark']) {
      const pane = el('div');
      pane.setAttribute('data-theme', t);
      pane.append(el('span', 'vs-tag', t), card(html));
      grid.append(pane);
    }
    zoomer.append(grid);
  } else {
    const pane = el('div', 'vsv-pane');
    pane.setAttribute('data-theme', theme);
    pane.append(card(html));
    zoomer.append(pane);
  }
  runScripts(zoomer);
  stage.append(zoomer);

  const edge = el('div', 'vsv-edge');
  edge.setAttribute('role', 'separator');
  edge.setAttribute('aria-orientation', 'vertical');
  edge.title = 'Drag to resize';

  const codePane = el('section', 'vsv-code');
  codePane.setAttribute('aria-label', 'Code');
  const codeHead = el('div', 'vsv-codehead');
  const lines = code.split('\n').length;
  codeHead.append(el('span', null, `HTML · ${lines.toLocaleString()} lines`));
  const wrap = el('button', 'vsv-btn', 'Wrap');
  wrap.type = 'button';
  wrap.setAttribute('aria-pressed', store.get('vs-wrap', 'false'));
  const copy2 = el('button', 'vsv-btn', 'Copy');
  copy2.type = 'button';
  codeHead.append(wrap, copy2);
  const pre = el('pre');
  const codeEl = el('code');
  pre.append(codeEl);
  let filled = false;
  const fillCode = () => {
    if (filled) return;
    filled = true;
    if (code.length < COLOUR_UNDER) codeEl.innerHTML = highlight(code);
    else codeEl.textContent = code;
  };
  codePane.append(codeHead, pre);
  codePane.dataset.wrap = wrap.getAttribute('aria-pressed');

  const notesPane = el('section', 'vsv-notes');
  notesPane.setAttribute('aria-label', 'Notes');
  const notesInner = el('div', 'vsv-notes-in');
  notesInner.innerHTML = notes || '<p>No notes for this one yet.</p>';
  notesPane.append(notesInner);

  body.append(stage, edge, codePane, notesPane);
  root.append(bar, body);

  // Views.
  const setView = (v) => {
    view = v;
    root.dataset.view = v;
    store.set('vs-view', v);
    for (const b of tabs.children) b.setAttribute('aria-selected', String(b.dataset.v === v));
    if (v === 'split' || v === 'code') fillCode();
  };
  tabs.addEventListener('click', (e) => {
    const b = e.target.closest('button');
    if (b) setView(b.dataset.v);
  });

  // Zoom.
  let zoom = Number(store.get('vs-zoom', 0)) || autoZoom();
  const setZoom = (z, save = true) => {
    zoom = Math.min(200, Math.max(50, Math.round(z)));
    zoomer.style.zoom = String(zoom / 100);
    level.textContent = `${zoom}%`;
    if (save) store.set('vs-zoom', String(zoom));
  };
  const step = (dir) => {
    const next = dir > 0 ? ZOOMS.find((z) => z > zoom) : [...ZOOMS].reverse().find((z) => z < zoom);
    setZoom(next ?? zoom);
  };
  out.addEventListener('click', () => step(-1));
  inn.addEventListener('click', () => step(1));
  level.addEventListener('click', () => setZoom(100));
  fit.addEventListener('click', () => {
    zoomer.style.zoom = '1';
    zoomer.style.width = 'max-content';
    const natural = zoomer.getBoundingClientRect().width;
    zoomer.style.width = '';
    const room = stage.clientWidth - 64;
    setZoom(natural > 0 ? (room / natural) * 100 : 100);
  });

  // Copy.
  const doCopy = async (b) => {
    try {
      await navigator.clipboard.writeText(code);
      b.dataset.done = 'Copied';
    } catch {
      b.dataset.done = 'Copy failed';
    }
    setTimeout(() => delete b.dataset.done, 1400);
  };
  copy.addEventListener('click', () => doCopy(copy));
  copy2.addEventListener('click', () => doCopy(copy2));
  wrap.addEventListener('click', () => {
    const on = wrap.getAttribute('aria-pressed') !== 'true';
    wrap.setAttribute('aria-pressed', String(on));
    codePane.dataset.wrap = String(on);
    store.set('vs-wrap', String(on));
  });

  // Split edge: drag to set the code pane's width, kept between pages.
  const savedW = store.get('vs-code-w', '');
  if (savedW) root.style.setProperty('--vsv-code-w', savedW);
  edge.addEventListener('pointerdown', (e) => {
    e.preventDefault();
    edge.setPointerCapture(e.pointerId);
    const box = body.getBoundingClientRect();
    const move = (ev) => {
      const w = Math.min(box.width - 240, Math.max(280, box.right - ev.clientX));
      root.style.setProperty('--vsv-code-w', `${Math.round(w)}px`);
    };
    const up = () => {
      edge.removeEventListener('pointermove', move);
      edge.removeEventListener('pointerup', up);
      store.set('vs-code-w', root.style.getPropertyValue('--vsv-code-w'));
    };
    edge.addEventListener('pointermove', move);
    edge.addEventListener('pointerup', up);
  });

  setView(view);
  setZoom(zoom, false);
  return root;
}
