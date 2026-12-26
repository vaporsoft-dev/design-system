// npm run check:files: uses FileDrop, FilePicker (scripts/filescheck.js) and the parts that need code
// (scripts/partscheck.js) in headless Chrome as a person does, and fails if one answers wrongly. --shots folder keeps pictures of their pages.
// Names after it check only those parts: npm run check:files -- Menu Toast.
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { openChrome } from './chrome.mjs';

const at = process.argv.indexOf('--shots'), shots = at > 0 && process.argv[at + 1];
const only = process.argv.slice(2).filter((a, i) => at < 0 || (i + 2 !== at && i + 2 !== at + 1));
const { url, send, close } = await openChrome(join(dirname(fileURLToPath(import.meta.url)), '..'));
let wrong, parts;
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
    for (let i = 0; i < 100 && !(await run('return document.readyState === "complete" && !!window.filesCheck && !!window.partsCheck').catch(() => false)); i++) await new Promise((r) => setTimeout(r, 50));
  };
  await load();
  wrong = only.length ? [] : await run(`const html = await Promise.all(['FileDrop', 'FilePicker'].map(async (n) => (await fetch('/components/' + n + '/snippet.html')).text()));
    page.innerHTML = html.join('').replace('<dialog class="fpk" open', '<dialog class="fpk"');
    return window.filesCheck();`);
  parts = (await run('return Object.keys(window.partsCheck)')).filter((n) => !only.length || only.includes(n));
  for (const name of parts) {
    await load();
    wrong.push(...await run(`const wrong = [], page = document.getElementById('page');
      const is = (what, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) wrong.push('${name}: ' + what + ': ' + JSON.stringify(got) + ' instead of ' + JSON.stringify(want)); };
      const own = await fetch('/components/${name}/snippet.html'); page.innerHTML = own.ok ? await own.text() : ''; // the window explorer is no component
      await new Promise((r) => setTimeout(r)); // the script sees new components after this
      // A part that throws or never answers fails alone.
      await Promise.race([window.partsCheck['${name}'](page, is), new Promise((_, no) => setTimeout(() => no(new Error('no answer after 30 s')), 30000))]).catch((e) => { wrong.push('${name}: ' + e.message); });
      return wrong;`));
  }
  await load();
  if (!only.length) wrong.push(...await run("return (await import('/scripts/exportcheck.js')).checkExport(document.getElementById('page'));"));
  if (shots) {
    mkdirSync(shots, { recursive: true });
    for (const name of ['FileDrop', 'FilePicker', 'Loader', 'Progress', ...parts]) for (const theme of ['light', 'dark']) for (const width of [900, 390]) {
      await send('Emulation.setDeviceMetricsOverride', { width, height: 800, deviceScaleFactor: 1, mobile: false }, sessionId);
      await load();
      const height = await run(`document.documentElement.dataset.theme = '${theme}'; const own = await fetch('/components/${name}/preview.html'); if (own.ok) page.innerHTML = await own.text(); else await window.partsCheck['${name}'](page, () => {}); await document.fonts.ready; await new Promise((r) => setTimeout(r, 900)); return document.documentElement.scrollHeight;`);
      const { result: { data } } = await send('Page.captureScreenshot', { captureBeyondViewport: true, clip: { x: 0, y: 0, width, height: Math.min(height, 4000), scale: 1 } }, sessionId);
      writeFileSync(join(shots, `${name}-${theme}-${width}.png`), Buffer.from(data, 'base64'));
    }
  }
} finally { await close(); }
for (const w of wrong) console.log(`✗ ${w}`);
console.log(`${wrong.length ? 'FAIL' : 'PASS'}: ${['FileDrop', 'FilePicker', ...parts, 'NftyExport'].join(', ')}, ${wrong.length} wrong answers.`);
process.exit(wrong.length ? 1 : 0);
