// Builds the font files the packages carry, from the full fonts:
//   platforms/xaml/fonts/<Family>/*.ttf   for WPF, Avalonia and WinUI
//   fonts/*.woff2                         for the web (the Japanese font in slices, see slice-kanji.mjs)
// Each file keeps the characters an interface needs and drops the rest, so all
// the fonts together stay near 1.5 MB. Run it only to change a font or its
// characters; the results are committed.
//
//   npm i --prefix <folder> @expo-google-fonts/{inter,jetbrains-mono,michroma,noto-sans-jp,space-grotesk}
//   node scripts/fonts/build-fonts.mjs <folder>
//
// Every font is under the SIL Open Font License 1.1, which allows subsets. The
// only reserved name among them is "Source" (Noto Sans JP), which no file uses.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import subsetFont from 'subset-font';

const root = path.join(path.dirname(fileURLToPath(import.meta.url)), '../..');
const from = process.argv[2] && path.resolve(process.argv[2], 'node_modules/@expo-google-fonts');
if (!from || !fs.existsSync(from)) {
  console.error('Usage: node scripts/fonts/build-fonts.mjs <folder with the @expo-google-fonts packages>');
  process.exit(1);
}

const range = (...pairs) => pairs.map(([a, b = a]) => Array.from({ length: b - a + 1 }, (_, i) => String.fromCodePoint(a + i)).join('')).join('');
// Latin, Greek and Cyrillic, punctuation, currency, arrows, maths and the box and block shapes.
const TEXT = range([0x20, 0x7e], [0xa0, 0x17f], [0x192], [0x218, 0x21b], [0x2bb, 0x2dd], [0x370, 0x3ff], [0x400, 0x4ff], [0x1e00, 0x1eff],
  [0x2000, 0x206f], [0x2070, 0x209f], [0x20a0, 0x20c0], [0x2100, 0x214f], [0x2150, 0x218f], [0x2190, 0x21ff], [0x2200, 0x22ff], [0x2300, 0x23ff], [0x2500, 0x25ff], [0x2700, 0x27bf], [0xfb00, 0xfb04]);
// Kana, Japanese punctuation and the 2,965 kanji of JIS X 0208 level 1, which covers everyday
// Japanese. Row and cell numbers map straight to EUC-JP bytes.
const eucJp = new TextDecoder('euc-jp');
const jisRows = (first, last) => {
  let out = '';
  for (let row = first; row <= last; row++) for (let cell = 1; cell <= 94; cell++) {
    const c = eucJp.decode(new Uint8Array([0xa0 + row, 0xa0 + cell]));
    if (!c.includes('\ufffd')) out += c;
  }
  return out;
};
const KANJI = jisRows(1, 1) + jisRows(4, 5) + jisRows(16, 47);

// Kept besides the basic names: the licence (13, 14), and the family and weight
// (16, 17) that WPF groups weights by. STAT goes: it describes the variable font
// each file was cut from, and WPF would take the weight from it, not the file.
const NAMES = [13, 14, 16, 17];

const FONTS = [
  { family: 'Michroma', pkg: 'michroma', text: TEXT, weights: { '400Regular': 'Regular' } },
  { family: 'SpaceGrotesk', pkg: 'space-grotesk', text: TEXT, weights: { '500Medium': 'Medium', '600SemiBold': 'SemiBold' } },
  { family: 'Inter', pkg: 'inter', text: TEXT, weights: { '400Regular': 'Regular', '500Medium': 'Medium', '600SemiBold': 'SemiBold' } },
  { family: 'JetBrainsMono', pkg: 'jetbrains-mono', text: TEXT, weights: { '400Regular': 'Regular', '500Medium': 'Medium', '600SemiBold': 'SemiBold' } },
  { family: 'NotoSansJP', pkg: 'noto-sans-jp', text: KANJI, weights: { '700Bold': 'Bold' } },
];

const xamlDir = path.join(root, 'platforms/xaml/fonts');
const webDir = path.join(root, 'fonts');
for (const dir of [xamlDir, webDir]) fs.rmSync(dir, { recursive: true, force: true });
fs.mkdirSync(webDir, { recursive: true });

const kb = (b) => `${(b.length / 1024).toFixed(0)} KB`;
await Promise.all(FONTS.map(async ({ family, pkg, text, weights }) => {
  const dir = path.join(xamlDir, family);
  fs.mkdirSync(dir, { recursive: true });
  const licence = fs.readFileSync(path.join(from, pkg, 'LICENSE_FONT'), 'utf8').replace(/\r\n/g, '\n');
  fs.writeFileSync(path.join(dir, 'OFL.txt'), licence);
  fs.writeFileSync(path.join(webDir, `${family}-OFL.txt`), licence);
  for (const [weight, name] of Object.entries(weights)) {
    const folder = path.join(from, pkg, weight);
    const source = fs.readFileSync(path.join(folder, fs.readdirSync(folder).find((f) => f.endsWith('.ttf'))));
    const [ttf, woff2] = await Promise.all(['truetype', 'woff2'].map((targetFormat) => subsetFont(source, text, { targetFormat, preserveNameIds: NAMES, dropTables: ['STAT'] })));
    fs.writeFileSync(path.join(dir, `${family}-${name}.ttf`), ttf);
    fs.writeFileSync(path.join(webDir, `${family}-${name}.woff2`), woff2);
    console.log(`${family}-${name}: ${kb(source)} -> ttf ${kb(ttf)}, woff2 ${kb(woff2)}`);
  }
}));
await import('./slice-kanji.mjs');
