import '../tokens/tokens.css';
import '../css/vaporsoft.css';
import './storybook.css';
import '../js/vaporsoft.js';
import { runScripts } from '../stories/card.js';
import version from '../build/version.json';
import { recoverStaleStories } from './recover-stale-stories.js';

if (import.meta.env.PROD) recoverStaleStories(version.buildId);

// Theme: light, dark, or both side by side. Components follow
// html[data-theme], exactly as on vaporsoft.dev and in the design canvas.
const withTheme = (storyFn, context) => {
  // The component viewer applies the theme itself, to the design only.
  if (context.parameters.vaporsoft?.viewer) return storyFn();
  const theme = context.globals.theme || 'light';
  const node = storyFn();
  const root = document.documentElement;
  const inDocs = context.viewMode === 'docs';
  // On a Docs page the page itself stays light so the written guide reads
  // cleanly; only the component frames take the chosen theme.
  root.setAttribute('data-theme', inDocs || theme === 'both' ? 'light' : theme);
  if (theme !== 'both') {
    runScripts(node);
    if (!inDocs) return node;
    const frame = document.createElement('div');
    frame.className = 'vs-frame';
    frame.setAttribute('data-theme', theme);
    frame.appendChild(node);
    return frame;
  }
  const grid = document.createElement('div');
  grid.className = 'vs-both';
  for (const t of ['light', 'dark']) {
    const pane = document.createElement('div');
    pane.setAttribute('data-theme', t);
    pane.innerHTML = `<span class="vs-tag">${t}</span>`;
    const copy = t === 'light' ? node : node.cloneNode(true);
    pane.appendChild(copy);
    grid.appendChild(pane);
  }
  runScripts(grid);
  return grid;
};

/** @type { import('@storybook/html-vite').Preview } */
export default {
  decorators: [withTheme],
  globalTypes: {
    theme: {
      description: 'Vaporsoft theme',
      toolbar: {
        title: 'Theme',
        icon: 'mirror',
        items: [
          { value: 'light', title: 'Light', icon: 'sun' },
          { value: 'dark', title: 'Dark', icon: 'moon' },
          { value: 'both', title: 'Side by side', icon: 'sidebyside' },
        ],
        dynamicTitle: true,
      },
    },
  },
  initialGlobals: { theme: 'light' },
  parameters: {
    layout: 'padded',
    backgrounds: { disable: true },
    controls: { disable: true },
    actions: { disable: true },
    interactions: { disable: true },
    docs: { toc: false, codePanel: false },
  },
};
