// npm run check:clip: opens the built site's clipping check
// (scripts/clipcheck.html) in headless Chrome and fails if anything is cut
// off. Run after `npm run build-storybook`. Uses the Chrome already on the
// machine (CHROME_BIN, or the one scripts/chrome.mjs finds) through the
// DevTools protocol, so it needs no packages. Pass ?only=... options as an
// argument, for example: npm run check:clip -- "only=components&names=Toolbar".
import { createServer } from 'node:http';
import { readFile, mkdtemp, rm } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { join, dirname, extname, normalize } from 'node:path';
import { tmpdir, availableParallelism } from 'node:os';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { findChrome } from './chrome.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const site = join(root, 'storybook-static');
const SHARDS = Math.max(2, Math.min(8, Math.floor(availableParallelism() / 2)));
const query = process.argv[2] ? `?${process.argv[2].replace(/^\?/, '')}` : '';
if (!existsSync(join(site, 'clipcheck.html'))) { console.error('Build the site first: npm run build-storybook'); process.exit(1); }

const chrome = findChrome();
if (!chrome) { console.error('No Chrome found. Set CHROME_BIN to a Chrome or Chromium binary.'); process.exit(1); }

// The built site on a local port.
const types = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.svg': 'image/svg+xml', '.png': 'image/png', '.woff2': 'font/woff2', '.ico': 'image/x-icon' };
const server = createServer(async (req, res) => {
  const path = normalize(decodeURIComponent(new URL(req.url, 'http://x').pathname)).replace(/^(\.\.[/\\])+/, '');
  const file = join(site, path.endsWith('/') ? `${path}index.html` : path);
  try { const body = await readFile(file); res.writeHead(200, { 'content-type': types[extname(file)] || 'application/octet-stream' }); res.end(body); }
  catch { res.writeHead(404); res.end(); }
});
await new Promise((r) => server.listen(0, '127.0.0.1', r));
const url = `http://127.0.0.1:${server.address().port}/clipcheck.html${query}`;

// Headless Chrome with the DevTools protocol on a free port.
const profile = await mkdtemp(join(tmpdir(), 'clip-'));
const proc = spawn(chrome, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--no-first-run', '--no-default-browser-check',
  '--hide-scrollbars', '--force-device-scale-factor=1', '--window-size=1920,1080', '--disable-gpu', '--no-sandbox',
  '--disable-renderer-backgrounding', '--disable-backgrounding-occluded-windows', '--disable-background-timer-throttling', 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
const wsUrl = await new Promise((resolve, reject) => {
  let err = '';
  proc.stderr.on('data', (d) => { err += d; const m = err.match(/DevTools listening on (ws:\/\/\S+)/); if (m) resolve(m[1]); });
  proc.on('exit', () => reject(new Error(`Chrome exited: ${err.slice(-500)}`)));
});

const ws = new WebSocket(wsUrl);
await new Promise((r, j) => { ws.onopen = r; ws.onerror = j; });
let seq = 0;
const pending = new Map();
ws.onmessage = (e) => { const m = JSON.parse(e.data); if (m.id && pending.has(m.id)) { pending.get(m.id)(m); pending.delete(m.id); } };
const send = (method, params = {}, sessionId) => new Promise((r) => { const id = ++seq; pending.set(id, r); ws.send(JSON.stringify({ id, method, params, sessionId })); });

// One page per shard, each in its own browser context: the story pages keep
// their view in localStorage, so they can't share one.
async function shard(i) {
  const { result: { browserContextId } } = await send('Target.createBrowserContext');
  const { result: { targetId } } = await send('Target.createTarget', { url: 'about:blank', browserContextId, newWindow: true });
  const { result: { sessionId } } = await send('Target.attachToTarget', { targetId, flatten: true });
  await send('Page.navigate', { url: `${url}${query ? '&' : '?'}shard=${i + 1}/${SHARDS}` }, sessionId);
  const started = Date.now();
  while (Date.now() - started < 20 * 60 * 1000) {
    await new Promise((r) => setTimeout(r, 1000));
    const r = await send('Runtime.evaluate', { expression: 'window.clipResults ? JSON.stringify(window.clipResults) : ""', returnByValue: true }, sessionId);
    const v = r.result?.result?.value;
    if (v) return JSON.parse(v);
  }
  throw new Error('The clipping check did not finish in 20 minutes.');
}

let code = 1;
try {
  const parts = await Promise.all([...Array(SHARDS).keys()].map(shard));
  const [issues, allowed, errors] = ['issues', 'allowed', 'errors'].map((k) => parts.flatMap((p) => p[k]));
  const runs = parts.reduce((n, p) => n + p.runs, 0), ms = Math.max(...parts.map((p) => p.ms));
  // One line per spot, with the runs it shows up in.
  const spots = new Map();
  for (const i of issues) {
    const key = [i.where, i.kind, i.path, i.clipper].join(' | ');
    const s = spots.get(key) || { ...i, runs: [] };
    s.runs.push(`${i.run} (${i.side} ${i.px}px)`);
    spots.set(key, s);
  }
  for (const s of spots.values()) {
    console.log(`✗ ${s.where}: ${s.kind}${s.text ? ` "${s.text}"` : ''} at ${s.path}${s.clipper ? `, clipped by ${s.clipper}` : ''}`);
    console.log(`    ${s.runs.slice(0, 4).join('; ')}${s.runs.length > 4 ? `; and ${s.runs.length - 4} more runs` : ''}`);
    console.log(`    ${s.facts}`);
  }
  for (const e of errors) console.log(`! ${e}`);
  console.log(`${spots.size ? 'FAIL' : 'PASS'}: ${spots.size} cut-off spots (${issues.length} across runs), ${allowed.length} allowed, ${errors.length} errors, ${runs} renders in ${Math.round(ms / 1000)} s.`);
  code = spots.size || errors.length ? 1 : 0;
} catch (e) {
  console.error(e.message);
} finally {
  ws.close();
  proc.kill();
  server.close();
  await rm(profile, { recursive: true, force: true }).catch(() => {});
}
process.exit(code);
