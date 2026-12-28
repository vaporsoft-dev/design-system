// The release version, and the rules that keep it from going wrong.
//
// One version for every package: "version" in package.json. npm takes it as
// is, and scripts/xaml/generate.mjs copies it into
// platforms/xaml/Directory.Build.props for the NuGet packages. It is set by
// hand and raised with the work that needs it, and follows Semantic
// Versioning 2.0.0 with an optional alpha, beta or rc label: 0.0.1-alpha,
// 0.2.0-beta.3, 1.0.0-rc.2, 1.0.0. A number repeats a label, so it starts at
// 2. Its git tag always adds a v in front (v0.0.1-alpha); the version itself
// never has one.
//
//   node scripts/version.mjs            prints the version after checking that
//                                       it is well formed, that package.json,
//                                       package-lock.json and the NuGet props
//                                       agree, and that CHANGELOG.md has a
//                                       section named after it.
//   node scripts/version.mjs --tag <tag>
//                                       also stops when the tag isn't v<version>.
//   node scripts/version.mjs --release  also stops when tag v<version> already
//                                       points at another commit, or when the
//                                       version is lower than one on npm or
//                                       NuGet, or equal to one there without
//                                       its tag on this commit (a re-run).
//   node scripts/version.mjs --missed <commit>
//                                       the same for a version that main has
//                                       passed without a release, in a checkout
//                                       of its commit. It may be lower than one
//                                       that is published. The commit has to be
//                                       one that main itself stood at.
import { readFileSync, readdirSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const read = (path) => readFileSync(join(root, path), 'utf8');
const missed = process.argv.includes('--missed');
const release = missed || process.argv.includes('--release');
const problems = [];

const pkg = JSON.parse(read('package.json'));
const { version } = pkg;
const RULE = /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-(alpha|beta|rc)(?:\.([2-9]|[1-9]\d+))?)?$/;
if (!RULE.test(version)) {
  problems.push(`package.json version "${version}" breaks the versioning rules: use MAJOR.MINOR.PATCH with an optional -alpha, -beta or -rc label, and .2, .3 and so on to repeat one, such as 0.0.1-alpha or 0.2.0-beta.3, with no v in front`);
}

const at = process.argv.indexOf('--tag');
if (at > 0 && process.argv[at + 1] !== `v${version}`) {
  problems.push(`the tag is ${process.argv[at + 1]}, but the version is v${version}`);
}

const lock = JSON.parse(read('package-lock.json'));
if (lock.version !== version || lock.packages?.['']?.version !== version) {
  problems.push(`package-lock.json says ${lock.version}, package.json says ${version}; run npm install`);
}
const props = (read('platforms/xaml/Directory.Build.props').match(/<Version>([^<]*)<\/Version>/) || [])[1];
if (props !== version) {
  problems.push(`platforms/xaml/Directory.Build.props says ${props}, package.json says ${version}; run npm run generate`);
}

const headings = read('CHANGELOG.md').split('\n').filter((l) => l.startsWith('## ')).map((l) => l.slice(3).trim());
if (!headings.includes(version)) problems.push(`CHANGELOG.md has no "## ${version}" section; add one with the change that raised the version`);

// Semantic Versioning order: 1.0.0-alpha < 1.0.0-alpha.2 < 1.0.0-beta < 1.0.0-rc.2 < 1.0.0.
export function compare(a, b) {
  const split = (v) => {
    const [core, pre] = v.split('-');
    return [core.split('.').map(Number), pre ? pre.split('.') : []];
  };
  const [ca, pa] = split(a);
  const [cb, pb] = split(b);
  for (let i = 0; i < 3; i++) if (ca[i] !== cb[i]) return ca[i] - cb[i];
  if (!pa.length || !pb.length) return pb.length - pa.length;
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    if (pa[i] === undefined) return -1;
    if (pb[i] === undefined) return 1;
    const na = /^\d+$/.test(pa[i]);
    const nb = /^\d+$/.test(pb[i]);
    if (na && nb && +pa[i] !== +pb[i]) return +pa[i] - +pb[i];
    if (na !== nb) return na ? -1 : 1;
    if (pa[i] !== pb[i]) return pa[i] < pb[i] ? -1 : 1;
  }
  return 0;
}

async function published(url, pick) {
  const res = await fetch(url);
  if (res.status === 404) return [];
  if (!res.ok) throw new Error(`${url} answered ${res.status}`);
  return pick(await res.json());
}

if (release && !problems.length) {
  const git = (...args) => execFileSync('git', args, { cwd: root, encoding: 'utf8' }).trim();
  const head = git('rev-parse', 'HEAD');
  if (missed) {
    const commit = process.argv[process.argv.indexOf('--missed') + 1];
    if (commit !== head) problems.push(`"${commit}" is not the full SHA of the commit that is checked out, ${head}`);
    if (!git('rev-list', '--first-parent', 'origin/main').split('\n').includes(head)) problems.push(`main never stood at ${head.slice(0, 7)}, so its version can't be released`);
    const now = JSON.parse(git('show', 'origin/main:package.json')).version;
    if (compare(version, now) >= 0) problems.push(`main is at ${now}; release ${version} without naming a commit`);
  }
  const tagged = git('ls-remote', '--tags', 'origin', `refs/tags/v${version}`).split(/\s+/)[0] || null;
  if (tagged && tagged !== head) problems.push(`tag v${version} already points at ${tagged.slice(0, 7)}; tags never move, so raise the version`);
  const rerun = tagged === head;
  const nugetIds = readdirSync(join(root, 'platforms/xaml'), { withFileTypes: true })
    .filter((d) => d.isDirectory())
    .flatMap((d) => readdirSync(join(root, 'platforms/xaml', d.name)).filter((f) => f.endsWith('.csproj'))
      .map((f) => (read(`platforms/xaml/${d.name}/${f}`).match(/<PackageId>([^<]*)<\/PackageId>/) || [])[1]))
    .filter(Boolean);
  const sources = [
    [pkg.name, `https://registry.npmjs.org/${pkg.name.replace('/', '%2f')}`, (j) => Object.keys(j.versions || {})],
    ...nugetIds.map((id) => [id, `https://api.nuget.org/v3-flatcontainer/${id.toLowerCase()}/index.json`, (j) => j.versions || []]),
  ];
  for (const [name, url, pick] of sources) {
    const versions = (await published(url, pick)).filter((v) => RULE.test(v));
    const newest = versions.sort(compare).at(-1);
    if (!missed && newest && compare(version, newest) < 0) problems.push(`${name} ${newest} is already published; ${version} would go backwards`);
    // The same version again only finishes a release that stopped halfway, from the commit it tagged.
    else if (!rerun && versions.includes(version)) problems.push(`${name} ${version} is already published; raise the version`);
  }
}

if (problems.length) {
  console.error(problems.map((p) => `- ${p}`).join('\n'));
  process.exit(1);
}
console.log(version);
