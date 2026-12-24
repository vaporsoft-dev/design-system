// Exercise the production Storybook manager, not the component preview alone.
// Run after npm run build-storybook. A nested URL mirrors a GitHub Pages project
// site. --shots <folder> optionally saves the reviewed browser frames.
import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { openChrome } from './chrome.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const index = JSON.parse(readFileSync(join(root, 'storybook-static/index.json'), 'utf8'));
const id = (title) => title.toLowerCase().replace(/[^a-z0-9]+/g, '-');
const titles = Object.values(index.entries).filter(({ tags }) => tags.includes('dev')).map(({ title }) => title.split('/'));
const roots = [...new Set(titles.map(([title]) => id(title)))];
const branches = new Set(titles.flatMap((parts) =>
  parts.slice(0, -1).map((_, i) => id(parts.slice(0, i + 1).join('-')))));
const shotsIndex = process.argv.indexOf('--shots');
const shots = shotsIndex === -1 ? null : process.argv[shotsIndex + 1];
const { url, send, close } = await openChrome(root);
const expand = 'Expand all categories', collapse = 'Collapse all categories';
const initialStory = '01-foundations-brand-logo--preview';
let verifiedBranches = 0;
try {
  const { result: { targetId } } = await send('Target.createTarget', { url: 'about:blank' });
  const { result: { sessionId } } = await send('Target.attachToTarget', { targetId, flatten: true });
  const call = (method, params = {}) => send(method, params, sessionId);
  const run = async (expression) => {
    const { result } = await call('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const wait = async (expression) => {
    for (let i = 0; i < 200; i++) {
      if (await run(`Boolean(${expression})`).catch(() => false)) return;
      await new Promise((resolve) => setTimeout(resolve, 50));
    }
    throw new Error('Timed out: ' + expression);
  };
  const button = (label) => `document.querySelector('button[aria-label="${label}"]')`;
  const selected = (story) => `document.querySelector('[data-item-id="${story}"][aria-selected="true"]')`;
  const key = async (name, code, virtual) => {
    await call('Input.dispatchKeyEvent', { type: 'keyDown', key: name, code, windowsVirtualKeyCode: virtual });
    await call('Input.dispatchKeyEvent', { type: 'keyUp', key: name, code, windowsVirtualKeyCode: virtual });
  };
  const action = async (label, keyboard = false) => {
    if (keyboard) {
      assert.equal(await run(`(${button(label)}.focus(), document.activeElement === ${button(label)})`), true);
      await key(' ', 'Space', 32);
    } else {
      const { x, y } = await run(`(() => { const r = ${button(label)}.getBoundingClientRect();
        return { x: r.x + r.width / 2, y: r.y + r.height / 2 }; })()`);
      await call('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
      await call('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
    }
  };
  const scroller = `(() => {
    let e = document.querySelector('#storybook-explorer-tree [role="treegrid"]');
    while (e && getComputedStyle(e).overflowY !== 'auto') e = e.parentElement;
    return e;
  })()`;
  const visible = `[...document.querySelectorAll('#storybook-explorer-tree [data-item-id][aria-expanded]')]
    .map(e => [e.dataset.itemId, e.getAttribute('aria-expanded')])`;
  const scan = () => run(`(async () => {
    const s = ${scroller};
    if (!s) throw new Error('Storybook tree scroller missing');
    const old = s.scrollTop, seen = {};
    for (let top = 0; ; top = Math.min(s.scrollHeight - s.clientHeight, top + Math.max(1, s.clientHeight / 2))) {
      s.scrollTop = top;
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      for (const [id, expanded] of ${visible}) seen[id] = expanded;
      if (s.scrollTop >= s.scrollHeight - s.clientHeight - 1) break;
    }
    s.scrollTop = old;
    return seen;
  })()`);
  const route = () => run("new URLSearchParams(location.search).get('path')");
  const story = () => run(`new URL(document.querySelector('#storybook-preview-iframe').src).searchParams.get('id')`);
  const checkExpanded = async () => {
    await wait(`document.querySelector('[data-item-id="01-foundations-brand"][aria-expanded="true"]')`);
    const seen = await scan();
    for (const branch of branches) assert.equal(seen[branch], 'true', 'Not expanded: ' + branch);
    assert.ok(Object.values(seen).every((value) => value === 'true'), 'A visible expandable group remains closed');
    verifiedBranches = Object.keys(seen).length;
  };
  const checkCollapsed = async () => {
    await wait(`!document.querySelector('#storybook-explorer-tree [aria-expanded="true"]')`);
    const seen = await scan();
    assert.deepEqual(Object.keys(seen).sort(), [...roots].sort());
    assert.ok(Object.values(seen).every((value) => value === 'false'));
  };
  const size = (width, height) => call('Emulation.setDeviceMetricsOverride', {
    width, height, deviceScaleFactor: 1, mobile: false,
  });
  const shot = async (name) => {
    if (!shots) return;
    mkdirSync(shots, { recursive: true });
    const { result: { data } } = await call('Page.captureScreenshot');
    writeFileSync(join(shots, name + '.png'), Buffer.from(data, 'base64'));
  };
  const navigate = async (path, theme = 'light') => {
    await call('Page.navigate', { url: `${url}/storybook-static/index.html?path=${path}&globals=theme:${theme}` });
    await wait(`document.querySelector('#storybook-explorer-tree [data-item-id]') && ${button(expand)} && ${button(collapse)}`);
    await wait(`document.querySelector('#storybook-preview-iframe')?.contentDocument?.readyState === 'complete'`);
  };
  const controlsFit = async () => assert.equal(await run(`(() => {
    const boxes = [${button(expand)}, ${button(collapse)}].map(e => e.getBoundingClientRect());
    return boxes.every(r => r.width > 0 && r.height > 0 && r.left >= 0 && r.right <= innerWidth &&
       r.top >= 0 && r.bottom <= innerHeight && document.elementFromPoint(r.x + r.width/2, r.y + r.height/2)?.closest('button')?.getAttribute('aria-label')?.endsWith('all categories'));
  })()`), true, 'Bulk action controls are clipped or covered');

  await size(1280, 900);
  await navigate('/story/' + initialStory);
  await wait(selected(initialStory));
  assert.equal(await run(`document.querySelector('[data-item-id="01-foundations-brand"]').getAttribute('aria-expanded')`), 'true');
  const initialRoute = await route();
  await controlsFit();
  await run(`${button(expand)}.focus()`);
  // Storybook's toolbar uses roving keyboard navigation.
  await key('ArrowRight', 'ArrowRight', 39);
  assert.equal(await run('document.activeElement?.getAttribute("aria-label")'), collapse);
  await action(expand);
  await checkExpanded();
  await wait(selected(initialStory));
  await shot('sidebar-light-expanded');
  assert.equal(await route(), initialRoute);
  assert.equal(await story(), initialStory);
  await action(collapse, true);
  await checkCollapsed();
  assert.equal(await route(), initialRoute);
  assert.equal(await story(), initialStory);
  await shot('sidebar-light-collapsed');
  await action(expand, true);
  await checkExpanded();
  await wait(selected(initialStory));

  // Search remains the standard Storybook search; Escape clears its query
  // without switching stories. Reload should again reveal the selected path.
  const search = '#storybook-explorer-searchfield';
  await run(`document.querySelector('${search}').focus()`);
  await call('Input.insertText', { text: 'Inspector' });
  await wait(`[...document.querySelectorAll('[role="option"]')].some(e => e.textContent.includes('Inspector'))`);
  await key('Escape', 'Escape', 27);
  await wait(`document.querySelector('${search}').value === ''`);
  assert.equal(await route(), initialRoute);
  await call('Page.reload');
  await wait(selected(initialStory));
  assert.equal(await route(), initialRoute);

  // A real dark canvas, not a recolored screenshot. Narrow desktop and docs
  // both retain the controls; single category navigation still works.
  await size(960, 720);
  await navigate('/story/' + initialStory, 'dark');
  await wait(selected(initialStory));
  await wait(`document.querySelector('#storybook-preview-iframe')?.contentDocument?.documentElement.dataset.theme === 'dark' ||
    !!document.querySelector('#storybook-preview-iframe')?.contentDocument?.querySelector('[data-theme="dark"]')`);
  await controlsFit();
  await action(collapse);
  await checkCollapsed();
  await shot('sidebar-dark-collapsed');
  await action(expand);
  await checkExpanded();
  await shot('sidebar-dark-expanded');
  await action(collapse);
  await checkCollapsed();
  const openRoot = "document.querySelector('[data-item-id=\"01-foundations\"] button[aria-label=\"Expand\"]')";
  await run(`${openRoot}.click()`);
  await wait(`document.querySelector('[data-item-id="01-foundations-brand"]')`);
  assert.equal(await run(`document.querySelector('[data-item-id="02-icons-and-glyphs"]').getAttribute('aria-expanded')`), 'false');
  // At the compact desktop width, icon-only actions remain keyboard
  // labelled and visible rather than wrapping out of the manager toolbar.
  await size(768, 720);
  await controlsFit();
  await action(expand, true);
  await checkExpanded();
  await shot('sidebar-compact-expanded');
  await action(collapse, true);
  await checkCollapsed();

  // Below Storybook's drawer breakpoint, bulk actions reveal and update the
  // same native tree; they must not silently emit into an unmounted sidebar.
  await size(500, 720);
  await wait('!document.getElementById("storybook-explorer-tree")');
  await controlsFit();
  await shot('sidebar-mobile-tools');
  await action(expand);
  await wait('document.getElementById("storybook-explorer-tree")');
  await checkExpanded();
  await shot('sidebar-mobile-expanded');
  await run(`document.querySelector('button[aria-label="Close menu"]').click()`);
  await wait('!document.getElementById("storybook-explorer-tree")');
  await action(collapse);
  await wait('document.getElementById("storybook-explorer-tree")');
  await checkCollapsed();
  await shot('sidebar-mobile-collapsed');
  await run(`document.querySelector('button[aria-label="Close menu"]').click()`);
  await size(960, 720);
  await navigate('/docs/start-here-overview--docs');
  await controlsFit();
  await action(expand);
  await checkExpanded();
  await action(collapse);
  await checkCollapsed();
  assert.equal(await story(), 'start-here-overview--docs');
  console.log(`PASS: ${roots.length} roots, ${verifiedBranches} expandable branches; nested manager navigation, keyboard, search, reload, light/dark, compact desktop, mobile drawer and docs.`);
} finally {
  await close();
}
