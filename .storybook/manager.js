import { addons } from 'storybook/manager-api';
import { dark } from './theme.js';

addons.setConfig({
  theme: dark,
  sidebar: { showRoots: true },
  layout: { showPanel: false, panelPosition: 'right' },
  // Each component page has its own bar with Design, Split, Code and Notes,
  // so Storybook's addon panel stays closed and the design gets the room.
  layoutCustomisations: {
    showPanel: () => false,
  },
});
