// Puts the weights of a font family in one file, a TrueType collection. WinUI 3 finds a weight only among the fonts of
// the file it is given; WPF and Avalonia find them in a folder. Tables that are the same in two weights are kept once.
//   node scripts/fonts/collection.mjs   writes platforms/xaml/winui/Fonts from platforms/xaml/fonts
import { copyFileSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const round4 = (n) => (n + 3) & ~3;

export function collection(fonts) {
  const parsed = fonts.map((b) => ({
    head: b.subarray(0, 12),
    tables: Array.from({ length: b.readUInt16BE(4) }, (_, i) => {
      const at = 12 + i * 16;
      return { record: Buffer.from(b.subarray(at, at + 16)), data: b.subarray(b.readUInt32BE(at + 8), b.readUInt32BE(at + 8) + b.readUInt32BE(at + 12)) };
    }),
  }));
  const header = Buffer.alloc(12 + 4 * fonts.length);
  header.write('ttcf', 0, 'latin1');
  header.writeUInt32BE(0x00010000, 4);
  header.writeUInt32BE(fonts.length, 8);
  let at = header.length;
  parsed.forEach((f, i) => { header.writeUInt32BE(at, 12 + 4 * i); at += 12 + 16 * f.tables.length; });

  const kept = new Map();
  const body = [];
  for (const { tables } of parsed) for (const { record, data } of tables) {
    const key = data.toString('latin1');
    if (!kept.has(key)) {
      kept.set(key, at);
      body.push(data, Buffer.alloc(round4(data.length) - data.length));
      at += round4(data.length);
    }
    record.writeUInt32BE(kept.get(key), 8);
  }
  return Buffer.concat([header, ...parsed.flatMap((f) => [f.head, ...f.tables.map((t) => t.record)]), ...body]);
}

const fonts = fileURLToPath(new URL('../../platforms/xaml/fonts', import.meta.url));
const out = fileURLToPath(new URL('../../platforms/xaml/winui/Fonts', import.meta.url));
mkdirSync(out, { recursive: true });
for (const family of readdirSync(fonts)) {
  const files = readdirSync(join(fonts, family)).filter((f) => f.endsWith('.ttf')).sort();
  writeFileSync(join(out, `${family}.ttc`), collection(files.map((f) => readFileSync(join(fonts, family, f)))));
  copyFileSync(join(fonts, family, 'OFL.txt'), join(out, `${family}.OFL.txt`));
}
