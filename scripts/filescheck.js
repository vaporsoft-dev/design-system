// Runs in the page scripts/check-files.mjs opens: uses the drop area and the picker as a person does
// and returns what went wrong. The page has the snippet of FileDrop, and the dialog of FilePicker closed.
window.filesCheck = async function () {
  const wrong = [], pick = document.querySelector('.fpk'), $ = (s) => pick.querySelector(s), all = (s) => [...pick.querySelectorAll(s)];
  const is = (what, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) wrong.push(`${what}: ${JSON.stringify(got)} instead of ${JSON.stringify(want)}`); };
  const wait = async (what, done) => { for (let i = 0; i < 100; i++) { if (done()) return; await new Promise((r) => setTimeout(r, 10)); } throw new Error([...wrong, `${what} does not happen`].join("; ")); };
  const key = (el, k, more) => el.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true, ...more }));
  const type = (el, text) => { el.value = text; el.dispatchEvent(new Event('input', { bubbles: true })); };

  // ---------- the drop area ----------
  const drop = document.querySelector('.drop'), input = drop.querySelector('input'), sent = [];
  input.accept = '.png,application/pdf'; drop.dataset.max = '1';
  drop.addEventListener('vs:files', (e) => sent.push(...e.detail.files));
  const file = (name, size, mime) => new File([new Uint8Array(size)], name, { type: mime });
  const drag = (kind, on, files) => {
    const data = new DataTransfer(); files.forEach((f) => data.items.add(f));
    const e = new DragEvent(kind, { bubbles: true, cancelable: true, dataTransfer: data }); on.dispatchEvent(e); return e;
  };
  const files = [file('a.png', 2048, 'image/png'), file('b.pdf', 10, 'application/pdf'), file('c.exe', 10, ''), file('d.png', 1048577, 'image/png')];
  const line = (n) => document.querySelectorAll('.upl .upr small')[n]?.textContent;
  drag('dragenter', drop, files);
  is('the line over the well', drop.querySelector('.drop-o')?.textContent, 'Release to add 4 files');
  is('the well is marked', drop.classList.contains('ov'), true);
  is('a drop beside the well is refused', drag('drop', document.body, files).defaultPrevented, true);
  is('files taken beside the well', sent.length, 0);
  drag('drop', drop, files);
  is('the well is no longer marked', drop.classList.contains('ov'), false);
  is('files sent', sent.map((f) => f.file.name), ['a.png', 'b.pdf']);
  is('files in the input', [...input.files].map((f) => f.name), ['a.png', 'b.pdf']);
  is('the lines', [0, 1, 2, 3].map(line), ['2 KB', '10 B', 'That file type is not allowed', 'Larger than 1 MB']);
  sent[0].progress(.5);
  is('half way', line(0), '1 KB of 2 KB');
  sent[0].done(); sent[1].fail('No connection');
  is('the end', [line(0), line(1)], ['Done \u00b7 2 KB', 'No connection']);
  is('a failed file leaves the input', input.files.length, 1);
  document.querySelector('[data-act=retry]').click();
  is('Retry sends it again', [sent.length, input.files.length], [3, 2]);
  document.querySelector('.upr [data-act=remove]').click();
  is('Remove', [sent[0].signal.aborted, input.files.length, document.querySelectorAll('.upr').length], [true, 1, 3]);

  // ---------- the picker ----------
  const tree = {
    '/': [{ name: 'Art', folder: true }, { name: 'notes.md', size: 12 }],
    '/Art': [{ name: 'scan 10.png', size: 100, modified: '2026-01-02' }, { name: 'scan 9.png', size: 200, modified: '2026-01-01' }, { name: 'text.pdf', size: 5 }, { name: 'Old', folder: true }],
    '/Art/Old': [],
  };
  let broken = true;
  const read = async (path) => { if (path === '/Broken' && broken) throw new Error('The server is off'); return tree[path] || []; };
  const names = () => all('.fpk-r b').map((b) => b.textContent), rows = () => all('.fpk-r'), row = (name) => rows().find((r) => r.querySelector('b').textContent === name);
  const places = [{ name: 'Art', path: '/Art' }, { name: 'Broken', path: '/Broken' }], field = $('.fpk-f>.iw input'), ok = $('.fpk-f .btn.p');

  let answer = window.vsFiles.open(pick, { read, places, path: '/Art', multiple: true, accept: 'Images: .png; Documents: .pdf' });
  await wait('listing', () => rows().length === 4);
  is('folders first, then by name', names(), ['Old', 'scan 9.png', 'scan 10.png', 'text.pdf']);
  is('the first row has the focus', document.activeElement === rows()[0], true);
  $('[data-sort=size]').click();
  is('largest first', names(), ['Old', 'scan 9.png', 'scan 10.png', 'text.pdf']);
  $('[data-sort=modified]').click(); $('[data-sort=modified]').click();
  is('oldest first', names().slice(1), ['text.pdf', 'scan 9.png', 'scan 10.png']);
  $('[data-sort=name]').click();
  $('.fpk-t .sel').click(); all('.fpk-t [role=option]')[1].click();
  is('images only', names(), ['Old', 'scan 9.png', 'scan 10.png']);
  type($('.fpk-b input'), '10');
  is('search', names(), ['scan 10.png']);
  type($('.fpk-b input'), 'zz');
  is('nothing found', $('.fpk-m b')?.textContent, 'Nothing found');
  type($('.fpk-b input'), '');
  row('scan 9.png').click(); key(document.activeElement, 'ArrowDown', { shiftKey: true });
  is('two names', field.value, '"scan 9.png" "scan 10.png"');
  ok.click();
  is('two files', (await answer).map((f) => [f.path, f.size]), [['/Art/scan 9.png', 200], ['/Art/scan 10.png', 100]]);
  is('the dialog is closed', pick.open, false);

  answer = window.vsFiles.open(pick, { read, places });
  await wait('the top folder', () => names().includes('notes.md'));
  key(rows()[0], 'Enter');
  await wait('Enter goes into a folder', () => names().includes('text.pdf'));
  is('the focus stays in the list', document.activeElement === rows()[0], true);
  is('the way', $('.bc').textContent, 'Files/Art');
  is('the place is marked', $('.fpk-s .on')?.textContent, 'Art');
  key(rows()[0], 'Backspace');
  await wait('Backspace goes back', () => names().includes('notes.md'));
  all('.fpk-s [data-path]')[1].click();
  await wait('a folder that fails', () => $('.fpk-m')?.textContent.includes('The server is off'));
  broken = false; $('.fpk-m .btn').click();
  await wait('Try again', () => $('.fpk-m b')?.textContent === 'This folder is empty');
  type(field, 'none.txt'); ok.click();
  is('an unknown name', $('.fpk-n').textContent, 'There is no \u201cnone.txt\u201d here.');
  $('.fpk-f .btn:not(.p)').click();
  is('Cancel', await answer, []);

  answer = window.vsFiles.open(pick, { read, path: '/Art', mode: 'save', name: 'text', accept: 'PDF: .pdf' });
  await wait('the save list', () => names().length === 2);
  ok.click();
  is('asks before it replaces', [ok.textContent, $('.fpk-n').textContent], ['Replace', 'text.pdf is already here. Replace it?']);
  type(field, 'a/b'); ok.click();
  is('a wrong name', $('.fpk-n').textContent.startsWith('A name can'), true);
  type(field, 'new'); key(field, 'Enter');
  is('saved as', await answer, [{ name: 'new.pdf', path: '/Art/new.pdf' }]);

  answer = window.vsFiles.open(pick, { read, path: '/Art', mode: 'folder' });
  await wait('folders only', () => names().join() === 'Old');
  ok.click();
  is('the open folder', (await answer).map((f) => f.path), ['/Art']);
  return wrong;
};
