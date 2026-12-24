// Runs in the page scripts/check-files.mjs opens: one function per component, which gets the snippet of the
// component in the page, uses it as a person does and tells what went wrong.
window.partsCheck = {};
(function (parts) {
  const key = (el, k, more) => { const e = new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true, ...more }); el.dispatchEvent(e); return e; };
  const type = (el, text) => { el.value = text; el.dispatchEvent(new Event('input', { bubbles: true })); };

  parts.SearchField = async (page, is) => {
    const box = page.querySelector('.srch'), field = box.querySelector('input'), hint = box.querySelector('.kbd'), heard = [];
    box.addEventListener('input', () => heard.push(field.value));
    key(document.body, '/');
    is('its key goes to the field', document.activeElement === field, true);
    is('its key is typed in the field', key(field, '/').defaultPrevented, false);
    type(field, 'akira');
    const clear = box.querySelector('.xb');
    is('with text', [hint.hidden, clear.hidden, clear.getAttribute('aria-label')], [true, false, 'Clear']);
    clear.click();
    is('the button clears', [field.value, hint.hidden, clear.hidden, document.activeElement === field], ['', false, true, true]);
    type(field, 'kata'); key(field, 'Escape');
    is('Esc clears', field.value, '');
    is('Esc on an empty field is left to the page', key(field, 'Escape').defaultPrevented, false);
    is('a list hears it all', heard, ['akira', '', 'kata', '']);
    const other = document.createElement('input'); page.append(other); other.focus();
    key(other, '/');
    is('its key in another field stays there', document.activeElement === other, true);
  };

  parts.Dialog = async (page, is) => {
    page.insertAdjacentHTML('beforeend', '<button id="opener">Open</button>' + page.querySelector('.dlg').outerHTML);
    const [one, two] = page.querySelectorAll('.dlg'), opener = page.querySelector('#opener'), at = () => document.activeElement;
    const button = (dlg, i) => dlg.querySelectorAll('.dlg-f button')[i];
    two.querySelector('.dlg-b').innerHTML = '<input aria-label="Name">';
    opener.focus();
    const first = vsDialog.open(one);
    is('a question starts on Cancel', at() === button(one, 0), true);
    const second = vsDialog.open(two, { outside: true });
    is('a form starts in its field', at() === two.querySelector('input'), true);
    is('only the top one dims', [one, two].map((d) => d.classList.contains('under')), [true, false]);
    is('open twice', await vsDialog.open(two).catch(() => 'refused'), 'refused');
    button(two, 1).click();
    is('the answer of a button', await second, 'save');
    is('the one below dims again', one.classList.contains('under'), false);
    const press = (dlg) => dlg.dispatchEvent(new MouseEvent('pointerdown', { bubbles: true }));
    press(one);
    is('a press outside is ignored', one.open, true);
    one.addEventListener('cancel', (e) => e.preventDefault(), { once: true });
    button(one, 0).click();
    is('the page can keep it open', one.open, true);
    button(one, 0).click();
    is('Cancel gives no answer', await first, '');
    is('the focus goes back', at() === opener, true);
    const third = vsDialog.open(two, { outside: true });
    press(two.querySelector('input'));
    is('a press inside does nothing', two.open, true);
    press(two);
    is('a press outside leaves', await third, '');
    const fourth = vsDialog.open(one);
    vsDialog.close(one, 7);
    is('an answer from code', await fourth, '7');
  };

  parts.Toolbar = async (page, is) => {
    const all = [...page.querySelectorAll('button')], at = () => all.indexOf(document.activeElement);
    all[0].focus();
    const go = (k) => { key(document.activeElement, k); return at(); };
    is('the keys go from button to button', ['ArrowRight', 'ArrowRight', 'ArrowLeft', 'End', 'ArrowRight', 'Home', 'ArrowLeft'].map(go), [1, 2, 1, 3, 3, 0, 0]);
    all[1].click();
    is('one tool of a group is on', all.slice(0, 2).map((b) => b.getAttribute('aria-pressed')), ['false', 'true']);
    const bar = page.querySelector('.tbar'), line = () => all.map((b) => { const r = b.getBoundingClientRect(); return Math.round((r.top + r.bottom) / 8); });
    if (!bar.getBoundingClientRect().width) return; // no layout to look at
    is('one line when it fits', new Set(line()).size, 1);
    bar.style.width = '150px';
    is('a group is never split', [line()[0] === line()[1], bar.scrollWidth <= bar.clientWidth], [true, true]);
  };
})(window.partsCheck);
