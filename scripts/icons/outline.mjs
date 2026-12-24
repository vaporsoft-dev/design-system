// Draws text inside an icon as outlines. An icon file is often shown where
// its font is not loaded (an <img>, a file manager, an app), and a missing
// font would change the label or drop the kanji.
import { readFileSync } from 'node:fs';
import { fmt, parseSvg } from '../xaml/svg.mjs';
import { textLayout } from '../xaml/text.mjs';

const layout = textLayout(JSON.parse(readFileSync(new URL('../xaml/text-outlines.json', import.meta.url), 'utf8')));

/** Path data for a line of text: { text, x, y, size, family, weight, anchor, spacing }. */
export function textSegs({ text, x, y, size, family = 'Noto Sans JP', weight = 700, anchor = 'middle', spacing = '', fit }) {
  return layout({ content: text, x, y, textLength: fit, lengthAdjust: fit && 'spacingAndGlyphs' }, {
    'font-family': family, 'font-weight': String(weight), 'font-size': String(size), 'text-anchor': anchor, 'letter-spacing': spacing,
  });
}

/** SVG path data with absolute coordinates. */
export function svgPath(segs) {
  let x, y;
  return segs.map(({ c, p }) => {
    if (c === 'Z') return 'Z';
    const [nx, ny] = p.slice(-2).map(fmt);
    const out = c === 'L' && ny === y ? `H${nx}` : c === 'L' && nx === x ? `V${ny}` : c + p.map(fmt).join(' ');
    [x, y] = [nx, ny];
    return out;
  }).join('');
}

/** An SVG source with every <text> replaced by its outline. */
export function outlineText(svg) {
  return svg.replace(/<text\b[^>]*>[^<]*<\/text>/g, (tag) => {
    const { attrs: a, children } = parseSvg(`<svg>${tag}</svg>`).children.find((c) => c.tag === 'text');
    const segs = textSegs({
      text: children.map((c) => c.text ?? '').join(''), x: Number(a.x), y: Number(a.y), size: parseFloat(a['font-size']),
      family: a['font-family'], weight: a['font-weight'], anchor: a['text-anchor'], spacing: a['letter-spacing'], fit: a.textLength && Number(a.textLength),
    });
    return `<path d="${svgPath(segs)}" fill="${a.fill}"/>`;
  });
}
