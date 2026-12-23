// The release version, and the rules that keep it from going wrong.
//
// One version for every package: "version" in package.json. npm takes it as
// is, and scripts/xaml/generate.mjs copies it into
// platforms/xaml/Directory.Build.props for the NuGet packages. It is set by
// hand, like akira's, and follows Semantic Versioning with an optional
// alpha, beta or rc label: 0.0.1-alpha, 0.2.0-beta.3, 1.0.0-rc.1, 1.0.0.
// Tags carry a v in front (v0.0.1-alpha); the version itself never does.
//
//   node scripts/version.mjs            prints the version after checking that
//                                       it is well formed, that package.json,
//                                       package-lock.json and the NuGet props
//                                       agree, and that CHANGELOG.md has a
//                                       section for it or an Unreleased one.
//   node scripts/version.mjs --release  also needs a CHANGELOG.md section named
//                                       after the version, and refuses a version
//                                       lower than one already on npm or NuGet.
import { readFileSync, readdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const read = (path) => readFileSync(join(root, path), 'utf8');
const release = process.argv.includes('--release');
const problems = [];

const pkg = JSON.parse(read('package.json'));
const { version } = pkg;
const RULE = /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-(alpha|beta|rc)(?:\.(0|[1-9]\d*))?)?$/;
if (!RULE.test(version)) {
  problems.push(`package.json version "${version}" breaks the versioning rules: use MAJOR.MINOR.PATCH with an optional -alpha, -beta or -rc label and number, such as 0.0.1-alpha or 0.2.0-beta.3, with no v in front`);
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
if (release ? !headings.includes(version) : !headings.includes(version) && !headings.includes('Unreleased')) {
  problems.push(release
    ? `CHANGELOG.md has no "## ${version}" section; rename Unreleased to the version before releasing`
    : 'CHANGELOG.md needs an "## Unreleased" section, or one named after the version');
}

// Semantic Versioning order: 1.0.0-alpha < 1.0.0-alpha.1 < 1.0.0-beta < 1.0.0-rc.1 < 1.0.0.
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
    // The same version again is a re-run that finishes a release; lower is a mistake.
    if (newest && compare(version, newest) < 0) problems.push(`${name} ${newest} is already published; ${version} would go backwards`);
  }
}

if (problems.length) {
  console.error(problems.map((p) => `- ${p}`).join('\n'));
  process.exit(1);
}
console.log(version);
