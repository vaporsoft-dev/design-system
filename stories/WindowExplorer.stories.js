import glyphs from '../scripts/windows/glyphs.json';
import { mountExplorer } from './window-explorer.js';
import './window-explorer.css';

export default {
  title: '10 Windows and surfaces/Windows and panes/Window explorer',
  tags: ['!autodocs'],
  parameters: { layout: 'fullscreen', vaporsoft: { name: 'WindowExplorer', viewer: true } },
};

export const Explorer = {
  name: 'Window explorer',
  render: (args, { globals }) => {
    const host = document.createElement('div');
    mountExplorer(host, glyphs, { theme: globals.theme });
    return host;
  },
};
