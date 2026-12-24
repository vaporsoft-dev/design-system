// The version a site pins to: the commit this build comes from (scripts/version.mjs is the package version).
// No tags until 1.0, so a version is a commit. jsDelivr serves any file in
// the repo at any commit, and a commit's files never change, so a link with
// a commit in it always loads the same bytes.
import { execSync } from 'node:child_process';

export const CDN = 'https://cdn.jsdelivr.net/gh/vaporsoft-dev/design-system';

const git = (root, args) => {
  try { return execSync(`git ${args}`, { cwd: root, stdio: ['ignore', 'pipe', 'ignore'] }).toString().trim(); } catch { return ''; }
};

export function version(root) {
  const commit = process.env.GITHUB_SHA || git(root, 'rev-parse HEAD') || 'main';
  const date = git(root, `log -1 --format=%cI ${commit}`) || null;
  const base = `${CDN}@${commit}`;
  return {
    commit,
    // Pages can be redeployed at the same package version or even the same
    // commit. Identify the CI artifact, not only its package/version pin.
    buildId: [commit, process.env.GITHUB_RUN_ID, process.env.GITHUB_RUN_ATTEMPT].filter(Boolean).join(':'),
    short: commit.slice(0, 7),
    date,
    base,
    tokens: `${base}/tokens/tokens.css`,
    css: `${base}/css/vaporsoft.min.css`,
    full: `${base}/css/vaporsoft.css`,
    parts: `${base}/css/parts/`,
    js: `${base}/js/vaporsoft.js`,
  };
}

// The tags a page puts in its <head> to load one version.
export function headTags(v, { css = v.css } = {}) {
  return [
    `<link rel="stylesheet" href="${v.tokens}">`,
    `<link rel="stylesheet" href="${css}">`,
    `<script src="${v.js}" defer></script>`,
  ].join('\n');
}

// The bare starter page: nothing but the skeleton, the pinned files and a theme.
export function starter(v, opts) {
  return `<!doctype html>
<html lang="en" data-theme="light">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Title</title>
${headTags(v, opts).replace(/^/gm, '  ')}
</head>
<body>
</body>
</html>
`;
}
