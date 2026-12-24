import { createElement } from 'react';
import { addons, types, useStorybookApi } from 'storybook/manager-api';
import { Button } from 'storybook/internal/components';
import { ExpandAltIcon, CollapseIcon } from '@storybook/icons';
import { styled } from 'storybook/theming';
import { STORIES_COLLAPSE_ALL, STORIES_EXPAND_ALL } from 'storybook/internal/core-events';
import order from './order.json';
import { dark } from './theme.js';

addons.setConfig({
  theme: dark,
  sidebar: {
    showRoots: true,
    // Storybook's native collapse-all event restores the initially open roots.
    // Derive the root IDs from the generated order so bulk collapse closes
    // every category; normal route navigation still expands its ancestors.
    collapsedRoots: order.filter((entry) => typeof entry === 'string')
      .map((title) => title.toLowerCase().replace(/[^a-z0-9]+/g, '-')),
  },
  layout: { showPanel: false, panelPosition: 'right' },
  // Each component page has its own bar with Design, Split, Code and Notes,
  // so Storybook's addon panel stays closed and the design gets the room.
  layoutCustomisations: {
    showPanel: () => false,
  },
});

// Storybook 11 supplies the toolbar addon slot and native tree events, but no
// sidebar-header addon slot. Use the manager toolbar rather than modifying
// sidebar DOM or taking ownership of Storybook's expansion state.
const ActionText = styled.span({
  whiteSpace: 'nowrap',
  '@media (max-width: 900px)': { display: 'none' },
});

function CategoryActions() {
  const api = useStorybookApi();
  const change = async (event) => {
    // The mobile drawer / hidden desktop sidebar is unmounted until opened.
    // Let Storybook reveal and focus its own navigation before dispatching.
    if (!document.getElementById('storybook-explorer-tree')?.getClientRects().length) {
      if (api.getNavAvailability() === 'unavailable') return;
      api.toggleNav(true);
      if (!await api.focusOnUIElement('storybook-explorer-tree', { forceFocus: true })) return;
      await new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done)));
    }
    api.emit(event);
  };
  return createElement('div', {
    role: 'group',
    'aria-label': 'Sidebar categories',
    style: { display: 'flex', gap: 2, flexShrink: 0 },
  },
  createElement(Button, {
    type: 'button', variant: 'ghost', size: 'small',
    ariaLabel: 'Expand all categories',
    onClick: () => change(STORIES_EXPAND_ALL),
  }, createElement(ExpandAltIcon, { 'aria-hidden': true }), createElement(ActionText, null, 'Expand all')),
  createElement(Button, {
    type: 'button', variant: 'ghost', size: 'small',
    ariaLabel: 'Collapse all categories',
    onClick: () => change(STORIES_COLLAPSE_ALL),
  }, createElement(CollapseIcon, { 'aria-hidden': true }), createElement(ActionText, null, 'Collapse all')));
}

addons.register('vaporsoft/sidebar', () => {
  addons.add('vaporsoft/sidebar/categories', {
    type: types.TOOL,
    title: 'Sidebar categories',
    match: ({ viewMode }) => viewMode === 'story' || viewMode === 'docs',
    render: CategoryActions,
  });
});
