// Builds the check app and runs it in light and in dark at the same time.
//   node scripts/xaml/winuicheck/run.mjs [--shots <folder>] [--package <folder>]   Windows only
// --package takes the design system from the packed package in that folder, as an app does, instead of from its source.
import { spawn, spawnSync } from 'node:child_process';
import { readFileSync, rmSync } from 'node:fs';
import { homedir } from 'node:os';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = fileURLToPath(new URL('.', import.meta.url));
const repo = fileURLToPath(new URL('../../..', import.meta.url));
const args = process.argv.slice(2);
const at = args.indexOf('--package');
const source = at < 0 ? null : resolve(args.splice(at, 2)[1]);
let out = `${here}bin/Debug/net10.0-windows10.0.19041.0/win-x64/`;
const options = [];
if (source) {
  const { version } = JSON.parse(readFileSync(join(repo, 'package.json'), 'utf8'));
  // NuGet keeps the first package it sees of a version, so an older build of this one has to go.
  rmSync(join(process.env.NUGET_PACKAGES || join(homedir(), '.nuget/packages'), 'vaporsoft.designsystem.winui', version), { recursive: true, force: true });
  // A folder of its own, emptied first, so nothing the package lacks is there from another build.
  out = `${here}bin/package/`;
  rmSync(out, { recursive: true, force: true });
  options.push(`-p:VaporsoftPackage=${version}`, `-p:RestoreAdditionalProjectSources=${source}`, `-p:OutputPath=${out}`, '-p:AppendTargetFrameworkToOutputPath=false', '-p:AppendRuntimeIdentifierToOutputPath=false');
}
const build = spawnSync('dotnet', ['build', here, '-nologo', '-v', 'q', ...options], { stdio: 'inherit' });
if (build.status !== 0) process.exit(1);

const exe = `${out}WinUiCheck.exe`;
const run = (theme) => new Promise((done) => {
  const child = spawn(exe, [repo, '--theme', theme, ...args], { timeout: 180_000 });
  let said = '';
  for (const stream of [child.stdout, child.stderr]) stream.on('data', (text) => { said += text; });
  child.on('error', (e) => { said += e.message; });
  child.on('close', (code) => { console.log(said.trim() || `winui ${theme}: no answer`); done(code === 0); });
});
const passed = await Promise.all(['Light', 'Dark'].map(run));
process.exit(passed.every(Boolean) ? 0 : 1);
