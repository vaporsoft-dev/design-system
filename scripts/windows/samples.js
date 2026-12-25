// The apps that the pages and the explorer show in a window. Every window shows the same one, NFTY, so what differs is
// the window. An app is what the parts say (its name, its pages, its open files) and body, what stands in the window.

// Pictures of 8 by 8 pixels, a letter for each color.
const INK = { r: '#a11f31', p: '#c3777e', o: '#e8912d', y: '#f6c453', b: '#7a4a2b', d: '#4a2c1a', s: '#8d9199', w: '#e9e6df', k: '#22242b', g: '#2f9e6b', l: '#7fd3a7', c: '#2f6fd6', a: '#8db8f5' };
const ART = {
  Chest: '......../dddddddd/dbbbbbbd/dbbyybbd/dddyyddd/dbbyybbd/dbbbbbbd/dddddddd', Lantern: '...ss.../..s..s../.kkkkkk./.koyyok./.kyoyyk./.koyyok./.kkkkkk./..kkkk..',
  Gem: '......../..llll../.lggggl./lgggglgg/.gglggg./..gggg../...gg.../........', Potion: '...bb.../...ww.../...ww.../..wppw../.wrrppw./.wrrrrw./.wrrrrw./..wwww..',
  Sword: '......sw/.....sws/....sws./k..sws../.ksws.../..kk..../.bk.k.../b.......', Key: '......../.yyy..../yo.oy.../y...yyyy/yo.oyoyo/.yyy.o.o/......../........',
  Heart: '......../.rr..rr./rpprrrrr/rprrrrrr/.rrrrrr./..rrrr../...rr.../........', Water: 'cccccccc/caaccccc/cccccaac/cccccccc/aacccccc/ccccaacc/cccccccc/cacccccc',
};
/** A picture as an svg: one path for each color, a run of pixels at a time. */
const art = (name, cls = '') => {
  const by = {};
  ART[name].split('/').forEach((row, y) => { for (const run of row.matchAll(/([a-z])\1*/g)) by[run[1]] = `${by[run[1]] || ''}M${run.index} ${y}h${run[0].length}v1h-${run[0].length}z`; });
  return `<svg${cls && ` class="${cls}"`} viewBox="0 0 8 8" shape-rendering="crispEdges" aria-hidden="true">${Object.entries(by).map(([c, d]) => `<path fill="${INK[c]}" d="${d}"/>`).join('')}</svg>`;
};

const heading = (title, note) => `<div class="vb-hd"><h3>${title}</h3><span>${note}</span></div>`;
const listing = (rows, on = 0) => `<div class="vb-list">${rows.map(([a, b, c, d], i) => `<a class="${i === on ? 'on' : ''}"><code>${a}</code><span>${b}</span><small>${c}</small><small>${d}</small></a>`).join('')}</div>`;
export const stat = (label, value, unit, part, hot = false) => `<div class="vb-stat${hot ? ' hot' : ''}"><small>${label}</small><b>${value}<em>${unit}</em></b><i style="--v:${part}%"></i></div>`;

/*
 * title: the heading of the page and the line beside it.   path, pages, files: what the parts of that name say; a page is [icon, name, count] and
 * a file [name, icon or picture].   other: another window of the app.   work: what is under way.   at: where you are in the page.   find: the hint in the search field.
 */
const app = (a) => ({ ...a, body: (head = true) => `${head ? heading(...a.title) : ''}${a.page}` });
export const APPS = {
  nfty: app({
    kanji: '彩', name: 'NFTY', id: 'VS-NF-01', version: '3.0.1', title: ['Kitchen', '128 wallpapers, newest first'], path: ['Library', 'Kitchen'], other: 'Workshop',
    pages: [['grid', 'Library', '128'], ['layers', 'Recipes', '24'], ['package', 'Sets', '4'], ['download', 'Exports', '']], files: [['Chest', art('Chest', 'vb-px')], ['Lantern', art('Lantern', 'vb-px')]],
    find: 'Find anything', work: 'set 2 of 4', state: 'Ready', facts: '128 wallpapers', at: '2 of 128',
    page: `<div class="gal" role="listbox" aria-label="Pictures">${Object.keys(ART).map((n, i) => `<div class="gal-t" role="option" aria-selected="${i === 1}" tabindex="${i === 1 ? 0 : -1}">${art(n)}<span>${n}</span></div>`).join('')}</div>`,
  }),
  kata: app({
    kanji: '形', name: 'Kata', id: 'VS-KT-01', version: '0.4.0', title: ['Sensors', '26 sensors, once a second'], path: ['Akira', 'studio-mac', 'Sensors'], other: 'Fans',
    pages: [['cpu', 'Sensors', '26'], ['fan', 'Fans', '3'], ['bell', 'Events', '']], files: [['studio-win', 'monitor'], ['studio-mac', 'monitor']],
    find: 'Search sensors', work: 'reading 2 of 3', state: 'Live', facts: '26 sensors · 1 Hz', at: '1 Hz',
    page: `<div class="vb-stats">${stat('CPU', '61', '°C', 61)}${stat('GPU', '54', '°C', 54)}${stat('Fan 2', '1,240', 'rpm', 48)}${stat('Load', '82', '%', 82, true)}</div>`,
  }),
  crispr: app({
    kanji: '切', name: 'CRISPR', id: 'VS-CR-01', version: '0.3.0', title: ['December', '4 assets, 220 MB'], path: ['studio', 'exports', 'December'], other: 'November',
    pages: [['image', 'Assets', '4'], ['sliders', 'Presets', '12'], ['clock', 'History', '']], files: [['wall-01', 'image'], ['loom-mark', 'image']],
    find: 'Search assets', work: 'file 3 of 4', state: 'Saved', facts: '4 assets', at: '2 of 4',
    page: listing([['.PNG', 'wall-01.png', '8.4 MB', 'Today'], ['.SVG', 'loom-mark.svg', '12 KB', 'Yesterday'], ['.JSON', 'preset.json', '2 KB', '18 Dec'], ['.ZIP', 'export-26-12.zip', '212 MB', '18 Dec']], 1),
  }),
  akira: app({
    kanji: '彰', name: 'Akira', id: 'VS-AK-01', version: '1.4.1', title: ['CPU package', 'Thread cpu.package.temp, once a second'], path: ['Fabric', 'studio-win', 'CPU'], other: 'GPU core',
    pages: [['cpu', 'Sensors', '26'], ['fan', 'Fans', '3'], ['terminal', 'Console', '']], files: [['cpu.package', 'cpu'], ['gpu.core', 'cpu']],
    find: 'Run a command', work: 'snapshot 2 of 4', state: 'Loom online', facts: '4 threads', at: '1 of 4',
    page: `<div class="vb-two">${listing([['T01', 'CPU package', '61 °C', ''], ['T02', 'GPU core', '54 °C', ''], ['T03', 'VRM', '88 °C', ''], ['T04', 'NVMe 0', '41 °C', '']])}` +
      '<dl class="vb-kv"><dt>Rate</dt><dd>1 Hz</dd><dt>Alert</dt><dd>above 85 °C</dd><dt>Source</dt><dd>ETW · Ryzen SMU</dd><dt>Loom</dt><dd>F-01 fabric</dd></dl></div>',
  }),
};
