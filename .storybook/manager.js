import { addons } from 'storybook/manager-api';
import { dark } from './theme.js';

addons.setConfig({
  theme: dark,
  sidebar: { showRoots: true },
});
