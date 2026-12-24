// Exercise the actual Storybook card and its source snippet, not a second implementation.
import { card, runScripts } from '../stories/card.js';

export async function checkExport(page) {
  const wrong = [];
  const check = (name, actual, expected) => {
    if (JSON.stringify(actual) !== JSON.stringify(expected))
      wrong.push('NftyExport: ' + name + ': ' + JSON.stringify(actual) + ' instead of ' + JSON.stringify(expected));
  };
  const tick = () => new Promise(resolve => setTimeout(resolve, 0));
  const html = await (await fetch('/components/NftyExport/preview.html')).text();
  const original = Object.getOwnPropertyDescriptor(window, 'showSaveFilePicker');
  const setPicker = fn => Object.defineProperty(window, 'showSaveFilePicker', { configurable: true, value: fn });
  const mount = async () => {
    const c = card(html); runScripts(c); page.replaceChildren(c); await tick();
  };
  const find = q => page.querySelector(q), button = () => find('[data-export]');
  const status = () => find('[role=status]').textContent;
  const deferred = () => { let resolve, reject; const promise = new Promise((ok, no) => { resolve = ok; reject = no; }); return { promise, resolve, reject }; };
  const waitUntil = async fn => {
    for (let i = 0; i < 250; i++) { if (fn()) return; await new Promise(r => setTimeout(r, 10)); }
    throw Error('Timed out waiting for export state; status: ' + status());
  };
  let root, temp;
  try {
    setPicker(undefined); await mount();
    check('unsupported browser does not claim a write', [button().disabled, status()], [true, 'File saving is unavailable in this browser.']);
    setPicker(async () => { throw new DOMException('cancel', 'AbortError'); }); await mount();
    check('initial count is actual selected items', find('[data-count]').textContent, '3 selected');
    const ex = find('.ex'); ex.style.width = '326px';
    check('narrow export action is fully readable', button().scrollWidth <= button().clientWidth + 1, true);
    check('narrow properties stack below the tiles', find('.insp').getBoundingClientRect().top >= find('.gal').getBoundingClientRect().bottom, true);
    ex.style.removeProperty('width');
    button().click(); await tick(); check('picker cancel', [status(), button().disabled], ['Save cancelled.', false]);
    const stages = ['write', 'close'];
    for (const stage of stages) {
      const gate = deferred(); let aborts = 0, calls = 0;
      setPicker(async () => { calls++; return { createWritable: async () => ({
        write: () => stage === 'write' ? gate.promise : Promise.resolve(),
        close: () => stage === 'close' ? gate.promise : Promise.resolve(), abort: async () => { aborts++; }
      }) }; });
      button().click(); await waitUntil(() => status() === 'Saving selection…');
      button().click();
      check(stage + ' pending, save disabled and no duplicate call', [status(), button().disabled, calls], ['Saving selection…', true, 1]);
      gate.reject(Error('private path must not be shown'));
      await waitUntil(() => !button().disabled);
      check(stage + ' rejected before success', [status(), aborts], ['Save failed.', 1]);
    }
    // Use a genuine browser writable, scoped to this disposable origin (no user files or picker UI).
    root = await navigator.storage.getDirectory(); temp = 'selection-' + crypto.randomUUID() + '.json';
    const handle = await root.getFileHandle(temp, { create: true });
    const picker = deferred();
    setPicker(() => picker.promise);
    const tile = find('[data-id="LOOM-02"]'); tile.dataset.privateFixture = 'not-for-export'; tile.click();
    const filter = find('input'); filter.value = '02'; filter.dispatchEvent(new Event('input', { bubbles: true }));
    check('hidden selections are preserved', [find('[data-count]').textContent, page.querySelectorAll('.gal-t:not([hidden])').length], ['4 selected', 1]);
    button().click(); await tick();
    check('no success while destination pending', [status(), button().disabled], ['Choosing a file…', true]);
    tile.click(); // Selection changes while the original request is pending must not change its payload.
    picker.resolve(handle); await waitUntil(() => !button().disabled);
    check('saved only after commit', status(), 'Saved 4 public sample IDs.');
    check('real file contents are the public snapshot only', JSON.parse(await (await handle.getFile()).text()),
      { items: ['LOOM-01', 'LOOM-02', 'LOOM-03', 'LOOM-05'] });
    filter.value = 'no-match'; filter.dispatchEvent(new Event('input', { bubbles: true }));
    check('no matches message', find('[data-empty]').hidden, false);
    find('[data-clear]').click(); check('clear includes filtered samples', [find('[data-count]').textContent, button().disabled], ['0 selected', true]);
  } finally {
    if (original) Object.defineProperty(window, 'showSaveFilePicker', original);
    else delete window.showSaveFilePicker;
    if (root && temp) await root.removeEntry(temp);
  }
  return wrong;
}
