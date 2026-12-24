// Exercise the shipped Storybook (not the source previews) under the Pages
// subdirectory, including a stale lazy-module map. Optional previous build:
//   node scripts/check-storybook-deployment.mjs path/to/previous/storybook-static
// This switches between two real built directories instead of retiring one
// chunk in the test server, to reproduce the deployment transition end-to-end.
import { createServer } from 'node:http';
import { readFile, readdir, writeFile, mkdir } from 'node:fs/promises';
import { resolve, sep, extname, join, basename } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';
import { openChrome } from './chrome.mjs';

const site = fileURLToPath(new URL('../storybook-static/', import.meta.url));
const current = resolve(site);
const previous = process.argv[2] ? resolve(process.argv[2]) : current;
const shots = process.env.VS_DEPLOYMENT_SHOTS;
const readJson = async (dir, f) => JSON.parse(await readFile(join(dir, f), 'utf8'));
const built = await readJson(current, 'version.json');
assert.match(built.buildId, /^[a-f0-9]{40}(?::\d+){0,2}$/i);
const old = await readJson(previous, 'version.json');
if (previous !== current) assert.notEqual(old.buildId, built.buildId, 'the two builds need distinct IDs');
const { entries } = await readJson(current, 'index.json');
const fileStories = Object.values(entries).filter(e => e.title.includes('/File icons/'));
assert.equal(fileStories.length, 9);
const gallery = Object.values(entries).find(e => e.title.endsWith('/Gallery'));
assert.ok(gallery);
const first = fileStories.find(e => e.title.endsWith('/Code'));
const media = fileStories.find(e => e.title.endsWith('/Media'));
const chunkFor = async (dir, story) => {
  const stem = basename(story.importPath, '.js');
  const found = (await readdir(join(dir, 'assets'))).filter(n => n.startsWith(stem + '-') && n.endsWith('.js'));
  assert.equal(found.length, 1, 'one production module for ' + stem);
  return found[0];
};
const codeChunk = await chunkFor(current, first);
const mediaChunk = await chunkFor(current, media);
const oldChunk = await chunkFor(previous, first);
if (previous !== current) assert.notEqual(oldChunk, codeChunk, 'the story module hash must change across builds');
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css',
  '.json': 'application/json', '.woff2': 'font/woff2', '.woff': 'font/woff', '.svg': 'image/svg+xml', '.png': 'image/png' };
const mount = '/design-system/';
const fakeNew = built.buildId === built.commit + ':999999999:1' ? built.commit + ':999999999:2' : built.commit + ':999999999:1';
let active, blocked, marker, markerFails, restore, missing, checks, managerLoads, standaloneLoads;
function reset(folder = current) {
  active = folder; blocked = new Set(); marker = null; markerFails = false; restore = false;
  missing = []; checks = 0; managerLoads = 0; standaloneLoads = 0;
}
reset();
const server = createServer(async (req, res) => {
  const u = new URL(req.url, 'http://localhost');
  const rel = decodeURIComponent(u.pathname.slice(mount.length)) || 'index.html';
  const path = resolve(active, rel);
  const reply = (status, type, body) => { res.writeHead(status, { 'Content-Type': type, 'Cache-Control': 'no-store' }); res.end(body); };
  if (!u.pathname.startsWith(mount) || !path.startsWith(active + sep)) return reply(404, 'text/plain', 'Not found');
  if (rel === 'index.html') managerLoads++;
  if (rel === 'iframe.html') standaloneLoads++;
  if (rel === 'version.json' && u.searchParams.has('check')) {
    checks++;
    if (markerFails === "network") return res.destroy();
    if (markerFails) return reply(503, 'text/plain', 'Unavailable');
    if (marker !== null) return reply(200, 'application/json', JSON.stringify({ ...built, buildId: marker }));
  }
  try {
    if (blocked.has(basename(path))) throw Error('retired module');
    reply(200, TYPES[extname(path)] || 'application/octet-stream', await readFile(path));
  } catch {
    missing.push(rel);
    if (restore && req.method === 'HEAD' && u.searchParams.has('check')) blocked.clear();
    reply(404, 'text/plain', 'Not found');
  }
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const base = `http://127.0.0.1:${server.address().port}${mount}`;
const chrome = await openChrome(current);
const { send, close } = chrome;
const storyRoute = e => '/story/' + e.id;
const managerUrl = e => base + '?path=' + storyRoute(e) + '&globals=theme:dark';
const frameUrl = e => base + 'iframe.html?id=' + e.id + '&viewMode=story';
const fresh = async (url) => {
  const { result: { browserContextId } } = await send('Target.createBrowserContext');
  const { result: { targetId } } = await send('Target.createTarget', { url: 'about:blank', browserContextId });
  const { result: { sessionId } } = await send('Target.attachToTarget', { targetId, flatten: true });
  const cd = (m, p = {}) => send(m, p, sessionId);
  await cd('Page.enable');
  await cd('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await cd('Page.navigate', { url });
  const evaluate = async expression => {
    const q = await cd('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (q.result?.exceptionDetails) throw Error(JSON.stringify(q.result.exceptionDetails));
    return q.result?.result?.value;
  };
  const wait = async (expression, name) => {
    for (let i = 0; i < 100; i++) {
      try { const v = await evaluate(expression); if (v) return v; } catch { /* navigation can replace the context */ }
      await new Promise(r => setTimeout(r, 150));
    }
    throw Error('Timed out: ' + name + '; ' + await evaluate('(document.querySelector("iframe")?.contentDocument || document).body?.innerText.slice(0, 400)'));
  };
  const doc = '(document.querySelector("iframe")?.contentDocument || document)';
  const navigate = async e => {
    await evaluate(`(() => { const u = new URL(location.href);
      u.searchParams.set('path', ${JSON.stringify(storyRoute(e))}); history.pushState({}, '', u);
      window.dispatchEvent(new PopStateEvent('popstate')); return true; })()`);
  };
  const rendered = e => wait(`(() => {const d=${doc}; return d.querySelector('.vsv-name h1')?.textContent === ${JSON.stringify(e.title.split('/').at(-1))} &&
    d.querySelector('.vsv-stage .vs-story svg') && d.querySelector('.vsv-pin')?.textContent;})()`, e.title);
  const error = chunk => wait(`${doc}.body?.innerText.includes(${JSON.stringify('Failed to fetch dynamically imported module: ' + base + 'assets/' + chunk)})`, 'a visible module loading error for ' + chunk);
  const screenshot = async name => {
    if (!shots) return;
    await mkdir(shots, { recursive: true });
    const shot = await cd('Page.captureScreenshot', { format: 'png' });
    await writeFile(join(shots, name + '.png'), Buffer.from(shot.result.data, 'base64'));
  };
  const done = () => send('Target.disposeBrowserContext', { browserContextId });
  return { evaluate, wait, navigate, rendered, error, screenshot, done };
};

try {
  // Keep a manager tab open on the preceding build, then retire its lazy module
  // without a navigation. The normal check simulates deployment; supplying
  // an older actual artifact replaces the entire directory on the server.
  reset(previous);
  let b = await fresh(managerUrl(gallery));
  await b.rendered(gallery);
  if (previous !== current) active = current;
  else { blocked.add(codeChunk); marker = fakeNew; restore = true; }
  await b.navigate(first);
  await b.rendered(first);
  assert.ok(missing.includes('assets/' + oldChunk), 'a retired module actually returned 404');
  assert.ok(checks >= 1, 'the live build marker was requested');
  assert.equal(managerLoads, 2, 'one manager reload, not a loop');
  assert.equal(await b.evaluate('new URL(location.href).searchParams.get("path")'), storyRoute(first));
  assert.equal(await b.evaluate('new URL(location.href).searchParams.get("globals")'), 'theme:dark');
  await b.screenshot('storybook-recovered-code');
  for (const e of fileStories) {
    await b.navigate(e); assert.equal(await b.rendered(e), built.short);
    const name = basename(e.importPath, '.stories.js');
    const source = await readFile(new URL('../components/' + name + '/preview.html', import.meta.url), 'utf8');
    const expected = [...source.matchAll(/<svg class="fi9\b/g)].length;
    const actual = await b.evaluate('document.querySelector("iframe").contentDocument.querySelectorAll(".vsv-stage .fi9").length');
    assert.ok(expected > 0); assert.equal(actual, expected, 'all file icon variants rendered in ' + e.title);
    await b.screenshot('storybook-' + name);
  }
  await b.navigate(gallery); await b.rendered(gallery);
  await b.done();
  console.log('Recovered an actual retired chunk; all nine file-icon pages and normal Gallery navigation loaded.');

  // Do not hide real import failures when the build did not change, or when
  // the version marker cannot be read. If the fresh page still fails, limit
  // recovery to one attempt per exact build transition in this tab.
  for (const mode of ['same build', 'unavailable marker', 'network failure', 'malformed marker', 'still missing after reload']) {
    reset();
    b = await fresh(managerUrl(gallery));
    await b.rendered(gallery);
    blocked.add(mediaChunk);
    if (mode === 'unavailable marker') markerFails = true;
    if (mode === 'network failure') markerFails = 'network';
    if (mode === 'malformed marker') marker = 'invalid';
    if (mode === 'still missing after reload') marker = fakeNew;
    await b.navigate(media);
    await b.error(mediaChunk);
    const retries = mode === 'still missing after reload' ? 2 : 1;
    // Wait for the guard's network check and attempted recovery.
    await b.wait(`new URL(location.href).searchParams.get('vs-build') ${retries === 2 ? '!== null' : '=== null'}`, mode);
    if (retries === 2) await b.error(mediaChunk);
    for (let i = 0; i < 50 && checks < retries; i++) await new Promise(r => setTimeout(r, 100));
    await new Promise(r => setTimeout(r, 600));
    assert.equal(managerLoads, retries, mode);
    assert.ok(checks >= retries, 'marker check for ' + mode);
    await b.done();
  }

  reset(); marker = fakeNew;
  b = await fresh(managerUrl(gallery)); await b.rendered(gallery);
  const reported = async message => b.evaluate(`(() => {const w=document.querySelector('iframe').contentWindow;
    const ev = new w.Event('vite:preloadError'); ev.payload = new w.Error(${JSON.stringify(message)});
    w.dispatchEvent(ev); return true;})()`);
  await reported('evaluation failed');
  await reported('Failed to fetch dynamically imported module: https://example.invalid/assets/code-12345678.js');
  await reported('Failed to fetch dynamically imported module: ' + base + 'assets/unversioned.js');
  await new Promise(r => setTimeout(r, 300));
  assert.equal(checks, 0, 'evaluation, external and non-hashed module errors do not consult marker or reload');
  await reported('Failed to fetch dynamically imported module: ' + base + 'assets/' + codeChunk);
  for (let i = 0; i < 50 && checks < 1; i++) await new Promise(r => setTimeout(r, 100));
  await new Promise(r => setTimeout(r, 400));
  assert.ok(checks >= 1, 'checked a changed marker for a module that still exists');
  assert.equal(managerLoads, 1, 'a still-published module does not cause a reload');
  await b.done();

  reset(); blocked.add(codeChunk); marker = fakeNew; restore = true;
  b = await fresh(frameUrl(first)); await b.rendered(first);
  assert.equal(standaloneLoads, 2, 'standalone preview also reloads once');
  assert.equal(await b.evaluate('new URL(location.href).searchParams.get("id")'), first.id);
  assert.equal(await b.evaluate('new URL(location.href).searchParams.get("viewMode")'), 'story');
  await b.screenshot('storybook-recovered-standalone');
  await b.done();
  console.log('PASS: same-build, unavailable, network failure and malformed marker, retry guard, evaluation error, standalone route.');
} finally {
  await close();
  await new Promise(r => server.close(r));
}
