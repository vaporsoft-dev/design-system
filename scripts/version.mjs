// Prints the release version for the current commit, with no git tags:
// major.minor from package.json, patch = number of commits on this branch.
// 0.1.0 in package.json and the 42nd commit give 0.1.42. Every push to main
// gets a new, ever-growing version, and re-running a build of the same commit
// gives the same version, so a re-run never publishes twice.
// Needs the full history (actions/checkout with fetch-depth: 0).
import { readFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';

const { version } = JSON.parse(readFileSync(new URL('../package.json', import.meta.url), 'utf8'));
const [major, minor] = version.split('.');
const commits = execFileSync('git', ['rev-list', '--count', 'HEAD'], { encoding: 'utf8' }).trim();
if (execFileSync('git', ['rev-parse', '--is-shallow-repository'], { encoding: 'utf8' }).trim() === 'true') {
  console.error('version.mjs needs the full git history; check out with fetch-depth: 0.');
  process.exit(1);
}
console.log(`${major}.${minor}.${commits}`);
