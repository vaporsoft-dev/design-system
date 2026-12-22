// Draws icon <text> as outlines from text-outlines.json, matching the
// browser's font, size, letter-spacing, text-anchor and textLength.

import { absolutize, transformSegs } from './svg.mjs';

export const textLayout = (outlines) => function layoutText({ content, x, y, textLength, lengthAdjust }, style) {
  const family = style['font-family'].split(',')[0].trim().replace(/^['"]|['"]$/g, '');
  const font = outlines.fonts[`${family}|${style['font-weight'] || '400'}`];
  if (!font) throw new Error(`no outlines for ${family}; run npm run xaml:outline`);
  const size = parseFloat(style['font-size']);
  const k = size / font.unitsPerEm;
  const ls = style['letter-spacing'] ? parseFloat(style['letter-spacing']) * (style['letter-spacing'].endsWith('em') ? size : 1) : 0;
  const chars = [...content];
  const glyphs = chars.map((ch) => {
    const g = font.glyphs[ch];
    if (!g) throw new Error(`no outline for ${JSON.stringify(ch)} in ${family}; run npm run xaml:outline`);
    return g;
  });
  const natural = glyphs.reduce((w, g) => w + g.advance * k + ls, 0);
  const sx = textLength && lengthAdjust === 'spacingAndGlyphs' ? textLength / natural : 1;
  const width = natural * sx;
  const anchor = style['text-anchor'] || 'start';
  let pen = anchor === 'middle' ? x - width / 2 : anchor === 'end' ? x - width : x;
  const segs = [];
  for (const g of glyphs) {
    if (g.d) segs.push(...transformSegs(absolutize(g.d), { a: k * sx, d: -k, e: pen, f: y }));
    pen += (g.advance * k + ls) * sx;
  }
  return segs;
};
