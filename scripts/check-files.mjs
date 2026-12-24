// npm run check:files: uses FileDrop and FilePicker in headless Chrome as a person does
// (scripts/filescheck.js) and fails if one answers wrongly. --shots folder keeps pictures of their pages.
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { openChrome } from './chrome.mjs';

const at = process.argv.indexOf('--shots'), shots = at > 0 && process.argv[at + 1];
const { url, send, close } = await openChrome(join(dirname(fileURLToPath(import.meta.url)), '..'));
let wrong;
try {
  const { result: { targetId } } = await send('Target.createTarget', { url: 'about:blank' });
  const { result: { sessionId } } = await send('Target.attachToTarget', { targetId, flatten: true });
  const run = async (expression) => {
    const { result } = await send('Runtime.evaluate', { expression: `(async () => { ${expression} })()`, awaitPromise: true, returnByValue: true }, sessionId);
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const load = async () => {
    await send('Page.enable', {}, sessionId);
    await send('Page.navigate', { url: `${url}/scripts/filescheck.html` }, sessionId);
    for (let i = 0; i < 100 && !(await run('return document.readyState === "complete" && !!window.filesCheck').catch(() => false)); i++) await new Promise((r) => setTimeout(r, 50));
  };
  await load();
  wrong = await run(`const html = await Promise.all(['FileDrop', 'FilePicker'].map(async (n) => (await fetch('/components/' + n + '/snippet.html')).text()));
    page.innerHTML = html.join('').replace('<dialog class="fpk" open', '<dialog class="fpk"');
    return window.filesCheck();`);
  if (shots) {
    mkdirSync(shots, { recursive: true });
    for (const name of ['FileDrop', 'FilePicker', 'Loader', 'Progress']) for (const theme of ['light', 'dark']) for (const width of [900, 390]) {
      await send('Emulation.setDeviceMetricsOverride', { width, height: 800, deviceScaleFactor: 1, mobile: false }, sessionId);
      await load();
      const height = await run(`document.documentElement.dataset.theme = '${theme}'; page.innerHTML = await (await fetch('/components/${name}/preview.html')).text(); await document.fonts.ready; await new Promise((r) => setTimeout(r, 900)); return document.documentElement.scrollHeight;`);
      const { result: { data } } = await send('Page.captureScreenshot', { captureBeyondViewport: true, clip: { x: 0, y: 0, width, height: Math.min(height, 4000), scale: 1 } }, sessionId);
      writeFileSync(join(shots, `${name}-${theme}-${width}.png`), Buffer.from(data, 'base64'));
    }
  }
} finally { await close(); }
for (const w of wrong) console.log(`✗ ${w}`);
console.log(`${wrong.length ? 'FAIL' : 'PASS'}: FileDrop and FilePicker, ${wrong.length} wrong answers.`);
process.exit(wrong.length ? 1 : 0);
