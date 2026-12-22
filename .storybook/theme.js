import { create } from 'storybook/theming';

const shared = {
  brandTitle: 'Vaporsoft 仮想 design system',
  brandUrl: 'https://vaporsoft.dev',
  fontBase: '"Inter", "Space Grotesk", system-ui, sans-serif',
  fontCode: '"JetBrains Mono", ui-monospace, monospace',
  colorPrimary: '#a11f31',
  appBorderRadius: 0,
  inputBorderRadius: 0,
};

export const light = create({
  ...shared,
  base: 'light',
  colorSecondary: '#a11f31',
  appBg: '#f5f5f3',
  appContentBg: '#ffffff',
  appPreviewBg: '#ffffff',
  appBorderColor: '#e7e7e4',
  textColor: '#07080b',
  barBg: '#ffffff',
  barSelectedColor: '#a11f31',
});

export const dark = create({
  ...shared,
  base: 'dark',
  colorSecondary: '#e5566b',
  appBg: '#07080b',
  appContentBg: '#050608',
  appPreviewBg: '#050608',
  appBorderColor: '#1d1e24',
  textColor: '#f2ede6',
  barBg: '#07080b',
  barSelectedColor: '#e5566b',
});
