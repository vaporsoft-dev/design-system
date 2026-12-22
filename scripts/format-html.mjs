// Pretty-prints component markup for the code blocks in Storybook, so the
// copied code reads one element per line instead of one 70 KB line.
// Only the displayed code is formatted; previews render the original markup.
// Inline elements and whole <svg> drawings stay on one line; <script>,
// <style>, <pre> and <textarea> keep their contents exactly as written.

const VOID = new Set('area base br col embed hr img input link meta source track wbr'.split(' '));
const RAW = new Set(['script', 'style', 'pre', 'textarea']);
const INLINE = new Set('a abbr b bdi bdo cite code data dfn em i kbd mark q s samp small span strong sub sup time u var label img input br wbr'.split(' '));
const TAG = /<!--[\s\S]*?-->|<\/([a-zA-Z][\w:-]*)\s*>|<([a-zA-Z][\w:-]*)((?:[^>"']|"[^"]*"|'[^']*')*?)(\/?)>/g;

// Index just past the </tag> that closes the element opened before `from`.
function closeOf(src, tag, from) {
  const re = new RegExp(`<(/?)${tag}(?=[\\s/>])[^>]*>`, 'gi');
  re.lastIndex = from;
  let depth = 1;
  let m;
  while ((m = re.exec(src))) {
    if (m[1]) depth--; else if (!m[0].endsWith('/>')) depth++;
    if (depth === 0) return re.lastIndex;
  }
  return src.length;
}

function parse(src) {
  const root = { children: [] };
  const stack = [root];
  const top = () => stack[stack.length - 1];
  let last = 0;
  let m;
  TAG.lastIndex = 0;
  while ((m = TAG.exec(src))) {
    if (m.index > last) top().children.push({ text: src.slice(last, m.index) });
    if (m[0].startsWith('<!--')) {
      top().children.push({ raw: m[0] });
    } else if (m[1]) {
      const name = m[1].toLowerCase();
      const at = stack.findLastIndex((n) => n.tag === name);
      if (at > 0) stack.length = at;
    } else {
      const tag = m[2].toLowerCase();
      if (tag === 'svg' || RAW.has(tag)) {
        const end = m[4] ? TAG.lastIndex : closeOf(src, tag, TAG.lastIndex);
        top().children.push({ tag, raw: src.slice(m.index, end), keep: RAW.has(tag) });
        TAG.lastIndex = end;
      } else {
        const node = { tag, open: m[0], children: [] };
        top().children.push(node);
        if (!VOID.has(tag) && !m[4]) stack.push(node);
      }
    }
    last = TAG.lastIndex;
  }
  if (last < src.length) top().children.push({ text: src.slice(last) });
  return root.children;
}

const isInline = (n) => n.text !== undefined || (n.raw !== undefined && !n.keep) ||
  (INLINE.has(n.tag) && n.children.every(isInline));

function inline(n) {
  if (n.text !== undefined) return n.text.replace(/\s+/g, ' ');
  if (n.raw !== undefined) return n.raw;
  if (VOID.has(n.tag)) return n.open;
  return n.open + n.children.map(inline).join('') + `</${n.tag}>`;
}

function block(n, ind, out) {
  if (n.raw !== undefined) { out.push(ind + n.raw); return; }
  if (VOID.has(n.tag)) { out.push(ind + n.open); return; }
  if (n.children.every(isInline)) {
    const one = n.children.map(inline).join('').trim();
    if (one.length <= WIDTH || !splittable(n.children)) {
      out.push(ind + n.open + one + `</${n.tag}>`);
      return;
    }
  }
  out.push(ind + n.open);
  lines(n.children, ind + '  ', out);
  out.push(ind + `</${n.tag}>`);
}

// A run of sibling elements with only whitespace between them can go one
// element to a line without changing what it says.
const WIDTH = 160;
const splittable = (run) => run.some((n) => n.text === undefined) &&
  run.every((n) => n.text === undefined || !n.text.trim());

function lines(nodes, ind, out) {
  let run = [];
  const flush = () => {
    const one = run.map(inline).join('').trim();
    if (one.length > WIDTH && splittable(run)) {
      for (const n of run) if (n.text === undefined) out.push(ind + inline(n));
    } else if (one) out.push(ind + one);
    run = [];
  };
  for (const n of nodes) {
    if (isInline(n)) run.push(n);
    else { flush(); block(n, ind, out); }
  }
  flush();
}

export function formatHtml(src) {
  const out = [];
  lines(parse(src), '', out);
  return out.join('\n');
}
