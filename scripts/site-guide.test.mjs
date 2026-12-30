// The guide on the website never names a version that can't be installed: scripts/site-guide.mjs on made-up registries.
// npm run check:guide
import { test, after, beforeEach, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { released, named, problems, waitFor, put, live } from './site-guide.mjs';
import { registries } from './version.mjs';

const root = fileURLToPath(new URL('..', import.meta.url));
const main = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8')).version;
const NPM = '@vaporsoft-dev/design-system';
const NUGET = registries().map((r) => r.name).filter((n) => n !== NPM);
const fast = { tries: 2, pause: 1, every: 1, minutes: 0.001 };
const realFetch = globalThis.fetch;
const packages = mkdtempSync(join(tmpdir(), 'site-guide-packages-'));
let dir;
let site;
let world; // what the registries and the website answer

beforeEach(() => {
  dir = mkdtempSync(join(tmpdir(), 'site-guide-'));
  site = join(dir, 'site');
  mkdirSync(site);
  writeFileSync(join(site, 'index.html'), 'Storybook');
  world = { latest: '0.12.0-alpha', npm: ['0.0.0-alpha', '0.9.0-alpha', '0.12.0-alpha'], nuget: Object.fromEntries(NUGET.map((n) => [n, ['0.9.0-alpha', '0.12.0-alpha']])), files: {}, down: null };
  globalThis.fetch = async (url) => {
    const { hostname, pathname } = new URL(url);
    world.asked?.(url);
    if (world.down === hostname) throw new TypeError('fetch failed');
    if (hostname === 'www.example.com') return new Response(world.files[pathname.slice(1)] ?? '', { status: pathname.slice(1) in world.files ? 200 : 404 });
    if (hostname === 'api.nuget.org') {
      const list = world.nuget[NUGET.find((n) => pathname.includes(`/${n.toLowerCase()}/`))];
      return list ? Response.json({ versions: list }) : new Response('', { status: 404 });
    }
    if (pathname.endsWith('.tgz')) return new Response(packed(pathname.match(/([^/]+)\.tgz$/)[1]));
    return Response.json({ 'dist-tags': { latest: world.latest }, versions: Object.fromEntries(world.npm.map((v) => [v, {
      get dist() { return { tarball: `https://registry.npmjs.org/${v}.tgz`, integrity: world.integrity ?? `sha512-${createHash('sha512').update(packed(v)).digest('base64')}` }; },
    }])) });
  };
});
afterEach(() => { globalThis.fetch = realFetch; rmSync(dir, { recursive: true, force: true }); });
after(() => rmSync(packages, { recursive: true, force: true }));

// The npm package of a version: the guide of this repo, as its release would have it.
function packed(version) {
  const at = join(packages, version);
  if (!existsSync(at)) {
    mkdirSync(join(at, 'package'), { recursive: true });
    cpSync(join(root, 'agent'), join(at, 'package/agent'), { recursive: true });
    for (const f of ['llms.txt', 'index.json', ...['avalonia', 'wpf', 'winui'].map((p) => `recipes/${p}/Sample.csproj`)]) {
      const file = join(at, 'package/agent', f);
      writeFileSync(file, readFileSync(file, 'utf8').replaceAll(main, version));
    }
    execFileSync('tar', ['-czf', 'package.tgz', 'package'], { cwd: at });
  }
  return readFileSync(join(at, 'package.tgz'));
}
const guide = (f = 'llms.txt') => readFileSync(join(site, f), 'utf8');
const publish = (version) => { world.npm.push(version); for (const n of NUGET) world.nuget[n].push(version); };

test('every install command of the guide is read, for every platform', () => {
  const list = named(readFileSync(join(root, 'agent/llms.txt'), 'utf8'));
  for (const name of [NPM, ...NUGET]) assert.ok(list.some(([n, v]) => n === name && v === main), `no command with a version for ${name}`);
});

test('a version that only main has never reaches the site', async () => {
  assert.equal(await put(site, '', fast), '0.12.0-alpha');
  for (const f of ['llms.txt', 'agent/llms.txt', 'agent/index.json', 'agent/recipes/winui/Sample.csproj']) {
    assert.deepEqual([...new Set(named(guide(f)).map(([, v]) => v))], ['0.12.0-alpha'], f);
  }
  assert.ok(existsSync(join(site, 'agent/recipes/web/settings.html')));
});

test('the guide of main fails the check until its version is released', async () => {
  const files = { 'llms.txt': readFileSync(join(root, 'agent/llms.txt'), 'utf8') };
  const wrong = problems(files, await released(fast)).join('\n');
  for (const name of [NPM, ...NUGET]) assert.ok(wrong.includes(`${name} ${main}, which is not on`), name);
  publish(main);
  world.latest = main;
  assert.deepEqual(problems(files, await released(fast)), []);
});

test('a release that stopped halfway does not count', async () => {
  world.npm.push('0.13.0-alpha');
  world.latest = '0.13.0-alpha';
  assert.equal((await released(fast)).version, '0.12.0-alpha');
  for (const n of NUGET.slice(1)) world.nuget[n].push('0.13.0-alpha');
  assert.equal((await released(fast)).version, '0.12.0-alpha');
  world.nuget[NUGET[0]].push('0.13.0-alpha');
  assert.equal((await released(fast)).version, '0.13.0-alpha');
});

test('a missed version never takes the place of latest, older or newer', async () => {
  publish('0.11.0-alpha');
  publish('0.12.1-alpha');
  assert.equal((await released(fast)).version, '0.12.0-alpha');
});

for (const host of ['registry.npmjs.org', 'api.nuget.org']) {
  test(`when ${host} can't be reached, nothing is put into the site`, async () => {
    world.down = host;
    await assert.rejects(put(site, '', fast), /did not answer/);
    assert.ok(!existsSync(join(site, 'llms.txt')) && !existsSync(join(site, 'agent')));
  });
}

test('a NuGet package that is new on main does not count until the guide names it', async () => {
  world.nuget[NUGET[0]] = null;
  const now = await released(fast);
  assert.equal(now.version, '0.12.0-alpha');
  const wrong = problems({ 'llms.txt': `# Vaporsoft design system 0.12.0-alpha\ndotnet add package ${NUGET[0]} --version 0.12.0-alpha` }, now);
  assert.deepEqual(wrong, [`llms.txt names ${NUGET[0]} 0.12.0-alpha, which is not on NuGet`]);
});

test('a release run waits until every registry lists the version', async () => {
  let asked = 0;
  world.asked = () => {
    asked++;
    if (asked === 6) { world.npm.push('0.13.0-alpha'); world.latest = '0.13.0-alpha'; world.down = 'api.nuget.org'; }
    if (asked === 40) { world.down = null; for (const n of NUGET) world.nuget[n].push('0.13.0-alpha'); }
  };
  assert.equal(await put(site, '0.13.0-alpha', { ...fast, minutes: 1 }), '0.13.0-alpha');
  assert.ok(asked >= 40);
  assert.ok(guide().startsWith('# Vaporsoft design system 0.13.0-alpha\n'));
});

test('a release run gives up when the version does not come, and changes nothing', async () => {
  await assert.rejects(put(site, '0.13.0-alpha', fast), /0\.13\.0-alpha is not listed yet/);
  assert.ok(!existsSync(join(site, 'llms.txt')));
  await assert.rejects(waitFor('0.13.0-alpha', fast));
});

test('a package that is not the one npm describes is refused', async () => {
  world.integrity = 'sha512-other';
  await assert.rejects(put(site, '', fast), /not the file that npm describes/);
});

test('the live check wants the deployed guide, with versions that the registries have', async () => {
  await put(site, '', fast);
  const files = ['llms.txt', 'agent/llms.txt', 'agent/index.json', ...['avalonia', 'wpf', 'winui'].map((p) => `agent/recipes/${p}/Sample.csproj`)];
  world.files = Object.fromEntries(files.map((f) => [f, guide(f)]));
  await live('https://www.example.com', site, fast);
  // An older or newer guide is still there.
  world.files['llms.txt'] = guide().replaceAll('0.12.0-alpha', '0.12.1-alpha');
  await assert.rejects(live('https://www.example.com', site, fast), /llms\.txt is not the file that was deployed[\s\S]*0\.12\.1-alpha, which is not on NuGet/);
  // The version has gone from a registry.
  world.files['llms.txt'] = guide();
  world.nuget[NUGET[0]] = ['0.9.0-alpha'];
  await assert.rejects(live('https://www.example.com', site, fast), /which is not on NuGet/);
});
