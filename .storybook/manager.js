import { addons } from 'storybook/manager-api';
import { dark } from './theme.js';

addons.setConfig({
  theme: dark,
  sidebar: { showRoots: true },
  // On a canvas, keep the preview full height and put the code beside it.
  panelPosition: 'right',
});
