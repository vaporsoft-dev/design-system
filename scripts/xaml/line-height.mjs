// Where text stands in its line. CSS puts half of the room a line height leaves above the text and half below. WPF and
// WinUI 3 put most of it above, so the text stands one or two pixels low beside an icon, a button or a field.

// Above and below the baseline, per em: the hhea table of each font.
const FONTS = { Display: [1.15625, 0.265625], Heading: [0.984, 0.292], Body: [0.96875, 0.2412], Mono: [1.02, 0.3], Kanji: [1.16, 0.288] };
const metrics = (font) => FONTS[font?.replace('Vs.Font.', '')] ?? FONTS.Body;

/** The room above the text, and below it, in CSS. Negative when the lines are closer than the letters are high. */
export function halfLeading(font, size, height) {
  const [above, below] = metrics(font);
  return (height - (above + below) * size) / 2;
}

/** How many whole pixels WPF and WinUI 3 draw the text too low. */
export function tooLow(font, size, height) {
  const [above, below] = metrics(font);
  return Math.round((height * above) / (above + below) - halfLeading(font, size, height) - above * size);
}
/** The value of RenderTransform that puts it right, or null. */
export const raise = (font, size, height) => { const px = tooLow(font, size, height); return px ? `1,0,0,1,0,${-px}` : null; };
