// Storybook lazy-loads the hashed module for each component. After a Pages
// deployment an open preview can still reference the previous build's chunks,
// now removed. Only recover if the live site confirms a different build.
export function recoverStaleStories(buildId) {
  if (!buildId) return;
  let checking = false;
  window.addEventListener('vite:preloadError', async (event) => {
    // Import rejection can also be an exception thrown by the story itself.
    // Recognize the browsers' network/module loading errors (and Vite's CSS
    // preload failure), not ordinary evaluation/rendering exceptions.
    const failure = /^(?:Failed to fetch dynamically imported module:\s*|error loading dynamically imported module:\s*|Importing a module script failed:\s*|Unable to preload CSS for\s+)(https?:\/\/\S+)$/i.exec(event.payload?.message || '');
    if (checking || !failure) return;
    checking = true;
    try {
      const asset = new URL(failure[1]), directory = new URL('assets/', location.href);
      // Don't reload for external assets, unversioned files or errors whose
      // browser doesn't identify a failed asset.
      if (asset.origin !== directory.origin || !asset.pathname.startsWith(directory.pathname) ||
          !/-[\w-]{8}\.(?:m?js|css)$/.test(asset.pathname)) return;
      const version = new URL('version.json', location.href);
      // Both the browser and the static host may have cached the old marker.
      version.searchParams.set('check', String(Date.now()));
      const response = await fetch(version, { cache: 'no-store', redirect: 'error' });
      if (!response.ok) return;
      const { buildId: latest } = await response.json();
      if (typeof latest !== 'string' || !/^[a-f0-9]{40}(?::\d+){0,2}$/i.test(latest) || latest === buildId) return;

      // A different marker alone doesn't prove this module has gone away.
      // A transient network/evaluation error against a still-published asset
      // should retain the error, not force a reload.
      asset.searchParams.set('check', String(Date.now()));
      const retired = await fetch(asset, { method: 'HEAD', cache: 'no-store', redirect: 'error' });
      if (![404, 410].includes(retired.status)) return;

      // Preserve the selected Storybook manager route when we are in its frame.
      // An independently embedded preview must not navigate its enclosing site.
      let target = window;
      try {
        const parent = window.parent;
        const directory = new URL('.', location.href);
        const url = new URL(parent.location.href);
        if (parent !== window && url.origin === directory.origin &&
            (url.pathname === directory.pathname || url.pathname === directory.pathname + 'index.html') &&
            url.searchParams.has('path')) target = parent;
      } catch { /* external frame */ }

      // Once per build transition, for the lifetime of this tab. If storage
      // isn't available, show Storybook's actual error rather than risk a loop.
      const key = 'vs:recovered:' + buildId + '>' + latest;
      if (sessionStorage.getItem(key)) return;
      sessionStorage.setItem(key, '1');
      const destination = new URL(target.location.href);
      destination.searchParams.set('vs-build', latest);
      target.location.replace(destination.href);
    } catch { /* Offline, unreadable marker or unavailable storage: leave the error visible. */ }
    finally { checking = false; }
  });
}
