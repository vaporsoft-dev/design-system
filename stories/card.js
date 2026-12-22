// Turns a component's preview HTML into a DOM node for Storybook.
// Strips the design-canvas header (Storybook's sidebar already names the
// section) and re-runs inline scripts, which innerHTML does not execute.
export function clean(html) {
  return html
    .replace(/<!--\s*@dsCard[^>]*-->\s*/g, '')
    .replace(/<div class="ch9">[\s\S]*?<!--\/ch9-->/g, '')
    .trim();
}

export function card(html) {
  const wrap = document.createElement('div');
  wrap.className = 'vs-story';
  wrap.innerHTML = clean(html);
  return wrap;
}

export function runScripts(root) {
  root.querySelectorAll('script').forEach((old) => {
    const s = document.createElement('script');
    for (const a of old.attributes) s.setAttribute(a.name, a.value);
    // Block scope so a script can run once per pane (side by side view).
    s.textContent = `{\n${old.textContent}\n}`;
    old.replaceWith(s);
  });
}
