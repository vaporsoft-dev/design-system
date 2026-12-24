// The apps that the pages and the explorer show in a window. An app is what the parts say (its name, its path, its
// documents) and what stands in the window: body, and side for the side panel.
import { g24 } from './parts.js';

const side = (...items) => `<nav class="vb-side">${items.join('')}</nav>`;
const line = (icon, label, n = '', on = false) => `<a class="${on ? 'on' : ''}">${g24(icon)}${label}${n ? `<small>${n}</small>` : ''}</a>`;
const heading = (label) => `<div class="vb-h">${label}</div>`;
const tile = (cells, on) => `<div class="vb-tile${on ? ' on' : ''}"><i>${cells.map((c) => `<b class="${c}"></b>`).join('')}</i></div>`;
const listing = (rows, on = 0) => `<div class="vb-list">${rows.map(([a, b, c, d], i) => `<a class="${i === on ? 'on' : ''}"><code>${a}</code><span>${b}</span><small>${c}</small><small>${d}</small></a>`).join('')}</div>`;
const TILES = [['', 'c', 'o', '', 'o', '', '', '', 'o'], ['', 'o', 'c', 'o', '', '', 'o', '', ''], ['', 'o', 'o', 'c', '', 'o', 'o', 'o', ''], ['', '', 'o', '', 'c', '', 'o', 'o', '']];
export const stat = (label, value, unit, part, hot = false) => `<div class="vb-stat${hot ? ' hot' : ''}"><small>${label}</small><b>${value}<em>${unit}</em></b><i style="--v:${part}%"></i></div>`;

export const APPS = {
  nfty: {
    kanji: '彩', name: 'NFTY', sub: 'loom-wallpaper.nfty', id: 'VS-NF-01', path: ['Kitchen', 'Chest demo', 'Lid'], tabs: ['Chest', 'Strongbox', 'Lantern'], views: [['grid', 'Library'], ['layers', 'Recipes'], ['package', 'Sets']], find: 'Find a recipe',
    state: 'Ready', facts: '2.13.0 · Windows 11',
    body: () => `<div class="vb-main"><div class="vb-ttl"><b>Library</b><small>128 wallpapers · newest first</small></div><div class="vb-grid">${TILES.map((t, i) => tile(t, i === 1)).join('')}</div></div>`,
    side: () => side(line('grid', 'Library', '128', true), line('star', 'Favourites', '12'), line('clock', 'Recent'), line('folder', 'Exports')),
  },
  kata: {
    kanji: '仮', name: 'Kata', sub: 'Sensors · live', id: 'VS-KT-01', path: ['Akira', 'studio-mac', 'Sensors'], tabs: ['Sensors', 'Fans', 'Events'], views: [['cpu', 'Sensors'], ['fan', 'Fans'], ['bell', 'Events']], find: 'Search sensors',
    state: 'Live', facts: '26 sensors · 1 Hz',
    body: () => `<div class="vb-main"><div class="vb-stats">${stat('CPU', '61', '°C', 61)}${stat('GPU', '54', '°C', 54)}${stat('Fan 2', '1,240', 'rpm', 48)}${stat('Load', '82', '%', 82, true)}</div></div>`,
    side: () => side(heading('Akira'), line('cpu', 'Sensors', '', true), line('fan', 'Fans'), line('bell', 'Events', '3'), heading('Devices'), line('monitor', 'studio-win'), line('monitor', 'studio-mac')),
  },
  crispr: {
    kanji: '形', name: 'CRISPR', sub: 'studio · 4 assets', id: 'VS-CR-01', path: ['studio', 'exports', 'December'], tabs: ['Assets', 'Presets', 'Log'], views: [['image', 'Assets'], ['sliders', 'Presets'], ['clock', 'History']], find: 'Search assets',
    state: 'Saved', facts: '0.3.0 · GNOME 47',
    body: () => `<div class="vb-main">${listing([['.PNG', 'wall-01.png', '8.4 MB', 'Today'], ['.SVG', 'loom-mark.svg', '12 KB', 'Yesterday'], ['.JSON', 'preset.json', '2 KB', '18 Dec'], ['.ZIP', 'export-26-12.zip', '212 MB', '18 Dec']], 1)}</div>`,
  },
  akira: {
    kanji: '彰', name: 'Akira', sub: 'cpu.package', id: 'VS-AK-01', path: ['Fabric', 'studio-win', 'CPU'], tabs: ['Sensors', 'Fans', 'Events'], views: [['cpu', 'Sensors'], ['fan', 'Fans'], ['terminal', 'Console']], find: 'Run a command',
    state: 'Loom online', facts: '1.4.1 · fabric',
    body: () => `<div class="vb-main vb-two">${listing([['T01', 'CPU package', '61 °C', ''], ['T02', 'GPU core', '54 °C', ''], ['T03', 'VRM', '88 °C', ''], ['T04', 'NVMe 0', '41 °C', '']])}` +
      '<dl class="vb-kv"><dt>Thread</dt><dd>cpu.package.temp</dd><dt>Rate</dt><dd>1 Hz</dd><dt>Alert</dt><dd>above 85 °C</dd><dt>Source</dt><dd>ETW · Ryzen SMU</dd><dt>Loom</dt><dd>F-01 fabric</dd></dl></div>',
  },
  tool: {
    kanji: '彩', name: 'Inspector', sub: '', id: 'VS-NF-02', path: ['Lid', 'Hinge'], tabs: ['Shape', 'Paint'], views: [['sliders', 'Shape'], ['brush', 'Paint']], find: 'Find',
    state: 'Lid', facts: '49 variants',
    body: () => '<div class="vb-tool"><label>Grain<span class="iw sm"><input value="12 %" aria-label="Grain"></span></label><label>Dither<span class="ch"><span class="swi on"></span></span></label></div>',
  },
};
