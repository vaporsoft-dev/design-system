// What a component's preview shows beside its snippet: the classes inside each
// instance, and the class attributes of the instances by the caption above them.
// The CSS parts and the agent index read it, so a variant that is shown works
// and can be found.
import { parseHtml, classes, elements, textOf } from './xaml/html.mjs';

const visit = (node, see, caption = 'Shown') => {
  for (const child of elements(node)) {
    // <div class="spc"><span class="cap"><b>01</b>Sizes</span> … the examples … </div>
    const cap = classes(child).includes('spc') && elements(child).find((c) => classes(c).includes('cap'));
    const here = cap ? textOf(cap).replace(/^\s*\d+\s*/, '').replace(/\s+/g, ' ').trim() : caption;
    see(child, here);
    visit(child, see, here);
  }
};

/** @returns {{ inside: Set<string>, shown: Record<string, string[]> }} */
export function variants(snippet, preview) {
  const root = new Set(elements(parseHtml(snippet)).flatMap(classes));
  const inside = new Set(), shown = {};
  visit(parseHtml(preview), (node, caption) => {
    if (!classes(node).some((c) => root.has(c))) return;
    classes(node).forEach((c) => inside.add(c));
    visit(node, (n) => classes(n).forEach((c) => inside.add(c)));
    const name = classes(node).filter((c) => !/^is-(hover|focus|active)$/.test(c)).join(' ');
    if (caption && !shown[caption]?.includes(name)) (shown[caption] ||= []).push(name);
  });
  return { inside, shown };
}
