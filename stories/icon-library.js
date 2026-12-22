// Icon library: every Vaporsoft icon on one fast page.
// Icons load as <img loading="lazy">, so only the ones on screen are fetched
// and drawn; filtering just hides cells. Picking an icon shows it large in
// both themes, its file paths and its SVG code, with copy buttons.
import manifest from '../icons/manifest.json';
import './icon-library.css';

const SETS = ['All', 'Glyphs', 'File icons', 'Folders', 'Places', 'Apps'];
const fileFor = (icon, pattern, theme, size) =>
  pattern.replace('{theme}', theme).replace('{size}', size === icon.sizes[0] ? '' : `-${size}`);
const el = (tag, cls, text) => {
  const n = document.createElement(tag);
  if (cls) n.className = cls;
  if (text != null) n.textContent = text;
  return n;
};

export function mountIconLibrary(host, base = 'icons/') {
  const icons = manifest.icons;
  const state = { q: '', set: 'All', theme: 'light', pick: null, size: null };
  host.replaceChildren();
  const root = el('div', 'vil');
  root.dataset.theme = 'light';

  // Toolbar: search, set filter, theme and count.
  const bar = el('div', 'vil-bar');
  const search = el('input', 'vil-search');
  search.type = 'search';
  search.placeholder = `Search ${icons.length} icons by name or group`;
  search.setAttribute('aria-label', 'Search icons');
  const segSet = el('div', 'vil-seg');
  segSet.setAttribute('role', 'group');
  segSet.setAttribute('aria-label', 'Icon set');
  for (const s of SETS) {
    const b = el('button', null, s);
    b.type = 'button';
    b.dataset.set = s;
    b.setAttribute('aria-pressed', String(s === state.set));
    segSet.append(b);
  }
  const segTheme = el('div', 'vil-seg');
  segTheme.setAttribute('role', 'group');
  segTheme.setAttribute('aria-label', 'Theme');
  for (const t of ['light', 'dark']) {
    const b = el('button', null, t === 'light' ? 'Light' : 'Dark');
    b.type = 'button';
    b.dataset.mode = t;
    b.setAttribute('aria-pressed', String(t === state.theme));
    segTheme.append(b);
  }
  const count = el('span', 'vil-count');
  bar.append(search, segSet, segTheme, count);

  // Grid, one section per set and group.
  const body = el('div', 'vil-body');
  const grid = el('div', 'vil-grid');
  const sections = [];
  const cells = [];
  let sec = null;
  icons.forEach((icon, i) => {
    const key = `${icon.set}/${icon.group}`;
    if (!sec || sec.key !== key) {
      const node = el('section', 'vil-sec');
      const h = el('h3', 'vil-h');
      h.append(el('span', null, icon.set === icon.group ? icon.set : `${icon.set} / ${icon.group}`), el('b'));
      const list = el('div', 'vil-cells');
      node.append(h, list);
      grid.append(node);
      sec = { key, set: icon.set, node, list, count: h.querySelector('b'), cells: [] };
      sections.push(sec);
    }
    const cell = el('button', 'vil-cell');
    cell.type = 'button';
    cell.dataset.i = i;
    cell.title = icon.name;
    const img = el('img');
    img.loading = 'lazy';
    img.decoding = 'async';
    img.alt = '';
    img.width = img.height = icon.set === 'Glyphs' ? 24 : 40;
    cell.append(img, el('span', null, icon.name));
    sec.list.append(cell);
    sec.cells.push(cell);
    cells.push({ icon, cell, img, sec, text: `${icon.name} ${icon.group} ${icon.set}`.toLowerCase() });
  });

  // Detail panel for the picked icon.
  const side = el('aside', 'vil-detail');
  side.setAttribute('aria-live', 'polite');
  body.append(grid, side);
  root.append(bar, body);
  host.append(root);

  const setImages = () => {
    for (const c of cells) c.img.src = base + fileFor(c.icon, c.icon.path, state.theme, c.icon.sizes[0]);
  };

  const apply = () => {
    const q = state.q.trim().toLowerCase();
    let shown = 0;
    for (const c of cells) {
      const on = (state.set === 'All' || c.icon.set === state.set) && (!q || c.text.includes(q));
      c.cell.hidden = !on;
      if (on) shown++;
    }
    for (const s of sections) {
      const n = s.cells.filter((c) => !c.hidden).length;
      s.node.hidden = n === 0;
      s.count.textContent = n;
    }
    count.textContent = `${shown} of ${icons.length}`;
  };

  const copy = async (button, text) => {
    try {
      await navigator.clipboard.writeText(await text);
      button.dataset.done = 'Copied';
    } catch {
      button.dataset.done = 'Copy failed';
    }
    setTimeout(() => delete button.dataset.done, 1400);
  };
  // The files carry an XML declaration and a large provenance <metadata>
  // block; the copied code is the drawing alone.
  const tidy = (svg) => svg
    .replace(/<\?xml[^>]*>\s*/, '')
    .replace(/<metadata>[\s\S]*?<\/metadata>/g, '')
    .replace(/\s+xmlns:c2pa="[^"]*"/, '')
    .trim();
  const fetchText = (url) => fetch(url).then((r) => {
    if (!r.ok) throw new Error(r.status);
    return r.text();
  }).then(tidy);

  const showDetail = () => {
    const icon = icons[state.pick];
    side.replaceChildren();
    if (!icon) {
      side.append(el('p', 'vil-empty', 'Pick an icon to see it large, with its files and code.'));
      return;
    }
    const size = state.size ?? icon.sizes[0];
    const head = el('div', 'vil-dhead');
    head.append(el('h3', null, icon.name), el('span', 'vil-key', icon.set === icon.group ? icon.set : `${icon.set} / ${icon.group}`));

    const tiles = el('div', 'vil-tiles');
    for (const t of ['light', 'dark']) {
      const tile = el('div', 'vil-tile');
      tile.dataset.theme = t;
      const img = el('img');
      img.alt = `${icon.name}, ${t}`;
      img.src = base + fileFor(icon, icon.path, t, size);
      img.width = img.height = Math.max(96, size * 2);
      tile.append(img, el('span', 'vil-key', `${t} · ${size} px`));
      tiles.append(tile);
    }

    const sizes = el('div', 'vil-seg vil-sizes');
    sizes.setAttribute('role', 'group');
    sizes.setAttribute('aria-label', 'Size');
    for (const s of icon.sizes) {
      const b = el('button', null, `${s} px`);
      b.type = 'button';
      b.dataset.size = s;
      b.setAttribute('aria-pressed', String(s === size));
      sizes.append(b);
    }

    const codePath = icon.code ? fileFor(icon, icon.code, '', size) : fileFor(icon, icon.path, state.theme, size);
    const files = el('dl', 'vil-files');
    const rows = icon.code
      ? [['Code (currentColor)', codePath], ['Light', fileFor(icon, icon.path, 'light', size)], ['Dark', fileFor(icon, icon.path, 'dark', size)]]
      : [['Light', fileFor(icon, icon.path, 'light', size)], ['Dark', fileFor(icon, icon.path, 'dark', size)]];
    for (const [k, v] of rows) files.append(el('dt', null, k), el('dd', null, `icons/${v}`));

    const actions = el('div', 'vil-actions');
    const svgText = fetchText(base + codePath);
    const mk = (label, fn) => {
      const b = el('button', 'vil-btn', label);
      b.type = 'button';
      b.addEventListener('click', () => copy(b, fn()));
      actions.append(b);
      return b;
    };
    mk('Copy SVG', () => svgText).classList.add('p');
    mk('Copy <img>', () => `<img src="icons/${codePath}" width="${size}" height="${size}" alt="">`);
    mk('Copy path', () => `icons/${codePath}`);
    const dl = el('a', 'vil-btn', 'Download');
    dl.href = base + codePath;
    dl.download = codePath.split('/').pop();
    actions.append(dl);

    const pre = el('pre', 'vil-code');
    pre.textContent = 'Loading…';
    svgText.then((t) => { pre.textContent = t.trim(); }, () => { pre.textContent = 'Could not load this file.'; });

    side.append(head, tiles, sizes, actions, files, pre);
  };

  // Events, delegated.
  let timer;
  search.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(() => { state.q = search.value; apply(); }, 80);
  });
  segSet.addEventListener('click', (e) => {
    const b = e.target.closest('button');
    if (!b) return;
    state.set = b.dataset.set;
    for (const x of segSet.children) x.setAttribute('aria-pressed', String(x === b));
    apply();
  });
  segTheme.addEventListener('click', (e) => {
    const b = e.target.closest('button');
    if (!b) return;
    state.theme = b.dataset.mode;
    root.dataset.theme = state.theme;
    for (const x of segTheme.children) x.setAttribute('aria-pressed', String(x === b));
    setImages();
  });
  grid.addEventListener('click', (e) => {
    const b = e.target.closest('.vil-cell');
    if (!b) return;
    grid.querySelector('.vil-cell[aria-current]')?.removeAttribute('aria-current');
    b.setAttribute('aria-current', 'true');
    state.pick = Number(b.dataset.i);
    state.size = null;
    showDetail();
    if (window.matchMedia('(max-width: 900px)').matches) side.scrollIntoView({ block: 'start', behavior: 'smooth' });
  });
  side.addEventListener('click', (e) => {
    const b = e.target.closest('[data-size]');
    if (!b) return;
    state.size = Number(b.dataset.size);
    showDetail();
  });

  setImages();
  apply();
  showDetail();
  return root;
}
