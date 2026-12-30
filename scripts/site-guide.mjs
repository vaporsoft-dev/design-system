// The guide for AI agents on the website: https://www.vaporsoft.dev/design-system/llms.txt and /agent/.
//
// The site is redeployed on every push to main, the packages only on a release, so the guide of main can name a
// version, and describe components, that nobody can install yet. The site therefore never serves the guide of main:
// it serves the one inside the npm package of the last released version, file for file. That is the newest version
// that npm calls latest or has before it, and that every NuGet package has too, so these never reach the site:
//   - a version that main has and that is not released yet
//   - a release that stopped halfway, on npm but not on NuGet
//   - a missed version, which npm gets under the tag "previous", when it is newer than latest
// A registry that does not answer is an error. Nothing is deployed then, and the site keeps the guide it has.
//
//   node scripts/site-guide.mjs <built site>            puts the guide of the last released version into the site
//   node scripts/site-guide.mjs <built site> <version>  the same for a release run: waits until every registry
//                                                       lists that version, up to an hour, since npm and NuGet
//                                                       process a package before they list it
//   node scripts/site-guide.mjs --live <address> <built site>
//                                                       checks what the address serves: the guide that was put into
//                                                       the built site, naming only versions the registries have
import { readFileSync, writeFileSync, existsSync, mkdirSync, mkdtempSync, rmSync, cpSync, realpathSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { RULE, compare, registries, ask } from './version.mjs';

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// The files that name a version.
const NAMING = ['llms.txt', 'agent/llms.txt', 'agent/index.json', ...['avalonia', 'wpf', 'winui'].map((p) => `agent/recipes/${p}/Sample.csproj`)];

/** What the registries have: { version, lists: { [package]: versions }, npm }. version is the last released one. */
export async function released(options) {
  const [npm, ...nuget] = await Promise.all(registries().map(async (r) => {
    const answer = await ask(r.url, options);
    return { name: r.name, answer, versions: (answer ? r.versions(answer) : []).filter((v) => RULE.test(v)) };
  }));
  const latest = npm.answer?.['dist-tags']?.latest;
  if (!RULE.test(latest)) throw new Error(`npm has no latest version of ${npm.name}`);
  // A NuGet package without any version is new on main and in no release yet. If the guide names it all the same, problems() says so.
  const version = npm.versions
    .filter((v) => compare(v, latest) <= 0 && nuget.every((n) => !n.versions.length || n.versions.includes(v)))
    .sort(compare).at(-1);
  if (!version) throw new Error('No version is on npm and on NuGet');
  return { version, lists: Object.fromEntries([npm, ...nuget].map((r) => [r.name, r.versions])), npm: npm.answer };
}

/** Each package and version that a text of the guide names: [package, version]. The package "" stands for all of them. */
export function named(text) {
  const all = (re) => [...text.matchAll(re)].map(([, name, version]) => [name, version]);
  return [
    ...all(/(Vaporsoft\.DesignSystem\.\w+) +(?:--version|-v) +([^\s`"]+)/g),
    ...all(/Include="(Vaporsoft\.DesignSystem\.\w+)" +Version="([^"]*)"/g),
    ...all(/packages\/(vaporsoft\.designsystem\.\w+)\/([^/\s]+)\//g),
    ...all(/(@vaporsoft-dev\/design-system)@([\w.-]*\w)/g),
    ...all(/^()# Vaporsoft design system (\S+)/gm),
    ...all(/^()"name": "Vaporsoft design system", "version": "([^"]*)"/gm),
  ];
}

/** Everything in the files of a guide that nobody can install, as sentences. files: { [path]: text }. */
export function problems(files, { version, lists }) {
  const found = [];
  const names = Object.keys(lists);
  for (const [file, text] of Object.entries(files)) {
    const list = named(text);
    if (!list.length) found.push(`${file} names no version`);
    for (const [name, v] of list) {
      if (v !== version) found.push(`${file} names ${name || 'version'} ${v}, but the last released version is ${version}`);
      for (const p of name ? [names.find((n) => n.toLowerCase() === name.toLowerCase()) ?? name] : names.filter((n) => lists[n].length)) {
        if (!lists[p]?.includes(v)) found.push(`${file} names ${p} ${v}, which is not on ${p.startsWith('@') ? 'npm' : 'NuGet'}`);
      }
    }
  }
  return [...new Set(found)];
}

/** Waits until the last released version is this one, or a later one, and every package has it. */
export async function waitFor(version, { minutes = 60, every = 30000, ...options } = {}) {
  const end = Date.now() + minutes * 60000;
  let said;
  for (;;) {
    let why;
    try {
      const now = await released(options);
      const missing = Object.keys(now.lists).filter((n) => !now.lists[n].includes(version));
      if (!missing.length && compare(now.version, version) >= 0) return now;
      why = missing.length ? `${missing.join(', ')}: ${version} is not listed yet` : `npm's latest is still ${now.version}`;
    } catch (e) {
      why = e.message;
    }
    if (Date.now() >= end) throw new Error(`${why}. The site keeps the guide it has. Run this job again once the version is listed.`);
    if (why !== said) console.log(`Waiting. ${why}.`);
    said = why;
    await sleep(every);
  }
}

/** The folder agent/ of the npm package of a version, unpacked in a temporary folder. */
async function guideOf(version, npm) {
  const { tarball, integrity } = npm.versions[version].dist;
  const res = await fetch(tarball, { signal: AbortSignal.timeout(60000) });
  if (!res.ok) throw new Error(`${tarball} answered ${res.status}`);
  const bytes = Buffer.from(await res.arrayBuffer());
  const hash = `sha512-${createHash('sha512').update(bytes).digest('base64')}`;
  if (hash !== integrity) throw new Error(`${tarball} is not the file that npm describes`);
  const dir = mkdtempSync(join(tmpdir(), 'guide-'));
  writeFileSync(join(dir, 'package.tgz'), bytes);
  execFileSync('tar', ['-xzf', 'package.tgz', 'package/agent'], { cwd: dir });
  return dir;
}

export async function put(site, wanted, options) {
  if (!existsSync(join(site, 'index.html'))) throw new Error(`${site} is not a built site`);
  const now = wanted ? await waitFor(wanted, options) : await released(options);
  const dir = await guideOf(now.version, now.npm);
  try {
    for (const f of ['agent', 'llms.txt']) rmSync(join(site, f), { recursive: true, force: true });
    mkdirSync(join(site, 'agent'));
    for (const f of ['llms.txt', 'index.json', 'recipes']) cpSync(join(dir, 'package/agent', f), join(site, 'agent', f), { recursive: true });
    cpSync(join(site, 'agent/llms.txt'), join(site, 'llms.txt'));
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
  const wrong = problems(filesOf(site), now);
  if (wrong.length) throw new Error(wrong.join('\n'));
  return now.version;
}

const filesOf = (site) => Object.fromEntries(NAMING.map((f) => [f, readFileSync(join(site, f), 'utf8')]));

/** Checks what an address serves. Pages and its cache can take some minutes to change, so it looks again until then. */
export async function live(address, site, { minutes = 15, every = 20000, ...options } = {}) {
  const base = address.replace(/\/*$/, '/');
  const expected = filesOf(site);
  const end = Date.now() + minutes * 60000;
  for (;;) {
    let wrong;
    try {
      const files = {};
      for (const f of NAMING) {
        const res = await fetch(`${base}${f}?at=${Date.now()}`, { signal: AbortSignal.timeout(20000), cache: 'no-store' });
        if (!res.ok) throw new Error(`${base}${f} answered ${res.status}`);
        files[f] = await res.text();
      }
      wrong = [...NAMING.filter((f) => files[f] !== expected[f]).map((f) => `${base}${f} is not the file that was deployed`), ...problems(files, await released(options))];
      if (!wrong.length) return;
    } catch (e) {
      wrong = [e.message];
    }
    if (Date.now() >= end) throw new Error(wrong.join('\n'));
    await sleep(every);
  }
}

if (process.argv[1] && realpathSync(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2);
  try {
    if (args[0] === '--live') {
      await live(args[1], args[2]);
      console.log(`${args[1]} serves the guide of a version that every registry has.`);
    } else if (args[0]) {
      const version = await put(args[0], args[1]);
      const main = JSON.parse(readFileSync(join(fileURLToPath(new URL('..', import.meta.url)), 'package.json'), 'utf8')).version;
      console.log(`The site has the guide of ${version}${version === main ? '' : `; ${main} is not released yet`}.`);
    } else throw new Error('Name the folder of the built site');
  } catch (e) {
    for (const line of e.message.split('\n')) console.error(`${process.env.GITHUB_ACTIONS ? '::error title=Public guide::' : '- '}${line}`);
    process.exit(1);
  }
}
