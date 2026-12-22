// The WPF and Avalonia versions of each component snippet, converted by
// scripts/xaml on every build. Loaded on demand, so the HTML-only pages
// carry none of it.
import report from '../platforms/xaml/snippets.json';

const files = import.meta.glob('../components/*/snippet.{wpf.xaml,avalonia.axaml}', { query: '?raw', import: 'default' });

export const LANGS = [['html', 'HTML'], ['wpf', 'WPF'], ['avalonia', 'Avalonia']];
export const LANG_NAMES = Object.fromEntries(LANGS);

/** { code } for a converted snippet, { webOnly: reason } otherwise. */
export async function xamlFor(name, lang) {
  const entry = report[name];
  if (!entry) return { webOnly: 'This component has no snippet.' };
  if (entry.status !== 'converted') return { webOnly: entry.reason };
  const load = files[`../components/${name}/snippet.${lang === 'wpf' ? 'wpf.xaml' : 'avalonia.axaml'}`];
  return load ? { code: await load() } : { webOnly: 'The XAML for this snippet is missing; run npm run xaml.' };
}
