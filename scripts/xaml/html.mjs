// Minimal HTML parser for component snippets: elements, attributes
// (quoted, unquoted and boolean), void elements, text and comments.
// Inline <svg> is kept as raw source so the icon reader can take it.

const VOID = new Set(['area', 'base', 'br', 'col', 'embed', 'hr', 'img', 'input', 'link', 'meta', 'source', 'track', 'wbr']);
const ENTITIES = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: '\u00a0', middot: '·', mdash: '—', ndash: '–', hellip: '…', times: '×', rarr: '→', larr: '←', copy: '©' };

export const decode = (s) =>
  s.replace(/&(#x[0-9a-f]+|#\d+|\w+);/gi, (m, e) =>
    e[0] === '#' ? String.fromCodePoint(e[1] === 'x' || e[1] === 'X' ? parseInt(e.slice(2), 16) : parseInt(e.slice(1), 10)) : ENTITIES[e] ?? m,
  );

export function parseHtml(src) {
  const root = { tag: '#root', attrs: {}, children: [] };
  const stack = [root];
  let i = 0;
  const top = () => stack[stack.length - 1];
  while (i < src.length) {
    if (src.startsWith('<!--', i)) {
      const end = src.indexOf('-->', i);
      i = end < 0 ? src.length : end + 3;
      continue;
    }
    if (src[i] === '<' && src[i + 1] === '/') {
      const end = src.indexOf('>', i);
      const tag = src.slice(i + 2, end).trim().toLowerCase();
      while (stack.length > 1 && top().tag !== tag) stack.pop();
      if (stack.length > 1) stack.pop();
      i = end + 1;
      continue;
    }
    if (src[i] === '<' && /[a-zA-Z]/.test(src[i + 1])) {
      const m = /^<([a-zA-Z][\w:-]*)/.exec(src.slice(i));
      const tag = m[1].toLowerCase();
      i += m[0].length;
      const attrs = {};
      const attrRe = /\s*(?:([^\s"'>/=]+)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'>]+)))?|(\/?>))/y;
      let selfClose = false;
      for (;;) {
        attrRe.lastIndex = i;
        const a = attrRe.exec(src);
        if (!a) throw new Error(`bad tag near ${src.slice(i, i + 40)}`);
        i = attrRe.lastIndex;
        if (a[5]) { selfClose = a[5] === '/>'; break; }
        attrs[a[1].toLowerCase()] = decode(a[2] ?? a[3] ?? a[4] ?? '');
      }
      const node = { tag, attrs, children: [] };
      if (tag === 'svg') {
        // Keep the whole <svg> as source text.
        const start = src.lastIndexOf('<svg', i);
        let depth = 1, j = i;
        if (selfClose) depth = 0;
        while (depth > 0) {
          const open = src.indexOf('<svg', j), close = src.indexOf('</svg>', j);
          if (close < 0) throw new Error('unclosed <svg>');
          if (open >= 0 && open < close) { depth++; j = open + 4; } else { depth--; j = close + 6; }
        }
        node.source = src.slice(start, j);
        i = j;
        top().children.push(node);
        continue;
      }
      top().children.push(node);
      if (!selfClose && !VOID.has(tag)) stack.push(node);
      continue;
    }
    const next = src.indexOf('<', i + 1);
    const text = src.slice(i, next < 0 ? src.length : next);
    i = next < 0 ? src.length : next;
    if (text) top().children.push({ tag: '#text', text: decode(text) });
  }
  return root;
}

export const classes = (node) => (node.attrs?.class || '').split(/\s+/).filter(Boolean);
export const elements = (node) => (node.children || []).filter((c) => c.tag !== '#text');
export const textOf = (node) =>
  node.tag === '#text' ? node.text : (node.children || []).map(textOf).join('');
