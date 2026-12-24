// Builds the check app and runs it in light and in dark at the same time.
//   node scripts/xaml/winuicheck/run.mjs [--shots <folder>]   Windows only
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const here = fileURLToPath(new URL('.', import.meta.url));
const repo = fileURLToPath(new URL('../../..', import.meta.url));
const build = spawnSync('dotnet', ['build', here, '-nologo', '-v', 'q'], { stdio: 'inherit' });
if (build.status !== 0) process.exit(1);

const exe = `${here}bin/Debug/net10.0-windows10.0.19041.0/win-x64/WinUiCheck.exe`;
const run = (theme) => new Promise((done) => {
  const child = spawn(exe, [repo, '--theme', theme, ...process.argv.slice(2)], { timeout: 180_000 });
  let said = '';
  for (const stream of [child.stdout, child.stderr]) stream.on('data', (text) => { said += text; });
  child.on('error', (e) => { said += e.message; });
  child.on('close', (code) => { console.log(said.trim() || `winui ${theme}: no answer`); done(code === 0); });
});
const passed = await Promise.all(['Light', 'Dark'].map(run));
process.exit(passed.every(Boolean) ? 0 : 1);
