// npm run check:clip: opens the built site's clipping check
// (scripts/clipcheck.html) in headless Chrome and fails if anything is cut
// off. Run after `npm run build-storybook`. Uses the Chrome already on the
// machine (see scripts/chrome.mjs), so it needs no packages. Pass ?only=... options as an
// argument, for example: npm run check:clip -- "only=components&names=Toolbar".
import { existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { availableParallelism } from 'node:os';
import { fileURLToPath } from 'node:url';
import { openChrome } from './chrome.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const site = join(root, 'storybook-static');
const SHARDS = Math.max(2, Math.min(8, Math.floor(availableParallelism() / 2)));
const query = process.argv[2] ? `?${process.argv[2].replace(/^\?/, '')}` : '';
if (!existsSync(join(site, 'clipcheck.html'))) { console.error('Build the site first: npm run build-storybook'); process.exit(1); }

const { url: base, send, close } = await openChrome(site);
const url = `${base}/clipcheck.html${query}`;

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
  await close();
}
process.exit(code);
