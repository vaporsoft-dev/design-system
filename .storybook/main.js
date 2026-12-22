import { readFileSync } from 'node:fs';

// Sidebar order, written by scripts/generate-stories.mjs from scripts/sections.json.
const order = JSON.parse(readFileSync(new URL('./order.json', import.meta.url), 'utf8'));

/** @type { import('@storybook/html-vite').StorybookConfig } */
export default {
  framework: '@storybook/html-vite',
  stories: ['../docs/**/*.mdx', '../stories/**/*.mdx', '../stories/**/*.stories.js'],
  addons: ['@storybook/addon-docs'],
  storySorts: [{ order }],
  staticDirs: [
    { from: '../icons', to: '/icons' },
    { from: '../css', to: '/css' },
    { from: '../tokens', to: '/tokens' },
    { from: '../js', to: '/js' },
    { from: '../build/site', to: '/' },
  ],
  core: { disableTelemetry: true },
  // The component CSS uses var() in places Lightning CSS's minifier rejects;
  // ship it unminified so it stays exactly as written.
  viteFinal: async (config) => {
    config.build = { ...(config.build || {}), cssMinify: false };
    return config;
  },
};
