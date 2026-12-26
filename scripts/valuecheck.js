// More of window.partsCheck (scripts/partscheck.js): the parts that hold a value, and what a form sends of them.
(function (parts) {
  const at = () => document.activeElement, wait = (ms = 0) => new Promise((r) => setTimeout(r, ms));
  const key = (el, k, more) => { const e = new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true, ...more }); el.dispatchEvent(e); return e; };
  const type = (el, text) => { el.value = text; el.dispatchEvent(new Event('input', { bubbles: true })); };
  const point = (el, kind, more) => el.dispatchEvent(new PointerEvent('pointer' + kind, { bubbles: true, cancelable: true, pointerId: 1, ...more }));
  const heard = (el, name = 'change') => { const log = []; el.addEventListener(name, () => log.push(vsValue.get(el))); return log; };
  const seen = (el) => !!el && el.getClientRects().length > 0;

  parts.DatePicker = async (page, is) => {
    const cal = page.querySelector('.cal'), title = () => cal.querySelector('.cal-t').textContent, days = () => [...cal.querySelectorAll('[role=gridcell]')], day = (n) => days().find((d) => !d.classList.contains('o') && d.textContent === String(n));
    const [back, next] = cal.querySelectorAll('.cal-h button'), log = heard(cal), lit = () => days().filter((d) => d.classList.contains('sl') || d.classList.contains('rg')).map((d) => d.textContent).join(' ');
    vsValue.set(cal, '2026-12-21');
    is('its month', [title(), lit(), vsValue.get(cal)], ['December 2026', '21', '2026-12-21']);
    is('the first is a Tuesday', days().findIndex((d) => d === day(1)) % 7, 1);
    next.click(); is('January has its own days', [title(), days().findIndex((d) => d === day(1)) % 7, days().filter((d) => !d.classList.contains('o')).length, lit()], ['January 2027', 4, 31, '']);
    next.click(); is('and February', [days().filter((d) => !d.classList.contains('o')).length, days().length % 7], [28, 0]);
    back.click(); back.click(); is('back at the day', lit(), '21');
    is('one day is in the tab order', days().filter((d) => d.tabIndex === 0).map((d) => d.textContent), ['21']);
    const go = (k, more) => { key(at(), k, more); return at().dataset.date; };
    day(21).focus();
    is('the keys', [go('ArrowRight'), go('ArrowDown'), go('ArrowLeft'), go('Home'), go('End'), go('ArrowUp')], ['2026-12-22', '2026-12-29', '2026-12-28', '2026-12-28', '2027-01-03', '2026-12-27']);
    is('by months and years', [go('PageDown'), go('PageDown', { shiftKey: true }), go('PageUp'), title()], ['2027-01-27', '2028-01-27', '2027-12-27', 'December 2027']);
    vsValue.set(cal, '2027-01-31'); days().find((d) => d.dataset.date === '2027-01-31').focus(); is('the 31st goes to the 28th', go('PageDown'), '2027-02-28');
    key(at(), 'Enter'); is('Enter picks', [vsValue.get(cal), log, at().getAttribute('aria-selected')], ['2027-02-28', ['2027-02-28'], 'true']);
    is('a day has its name', at().getAttribute('aria-label'), 'Sunday 28 February 2027');
    cal.dataset.min = '2027-02-10'; cal.dataset.max = '2027-02-20'; vsValue.set(cal, '2027-02-15');
    is('outside its limits', [day(9).getAttribute('aria-disabled'), day(10).getAttribute('aria-disabled'), day(21).getAttribute('aria-disabled')], ['true', null, 'true']);
    day(9).click(); is('can not be picked', vsValue.get(cal), '2027-02-15'); delete cal.dataset.min; delete cal.dataset.max;
    // From and to.
    cal.dataset.range = ''; vsValue.set(cal, ['2026-12-14', '2026-12-18']); log.length = 0;
    is('a range', [lit(), vsValue.get(cal)], ['14 15 16 17 18', ['2026-12-14', '2026-12-18']]);
    day(23).click(); is('the first end alone is no range yet', [lit(), log.length], ['23', 0]);
    point(day(25), 'over'); is('it shows where it would go', lit(), '23 24 25');
    day(20).click(); is('the second end can be before it', [lit(), vsValue.get(cal), log.length], ['20 21 22 23', ['2026-12-20', '2026-12-23'], 1]);
    // In a field.
    page.innerHTML = `<span class="iw"><input id="when" value="3 Feb 2027"><button class="xb" type="button" aria-label="Choose a date" aria-haspopup="dialog" aria-controls="cal">x</button></span><div class="cal" id="cal" role="dialog" aria-label="Choose a date" hidden>${cal.innerHTML}</div>`; await wait();
    const inp = page.querySelector('#when'), b = page.querySelector('.xb'), c = page.querySelector('.cal'), told = []; inp.addEventListener('change', () => told.push(inp.value));
    b.click(); is('it opens on the day of the field', [seen(c), at().dataset.date], [true, '2027-02-03']);
    key(at(), 'ArrowRight'); key(at(), 'Enter'); is('a pick writes it and closes', [inp.value, seen(c), told], ['4 Feb 2027', false, ['4 Feb 2027']]);
    const put = (t) => { inp.value = t; inp.dispatchEvent(new Event('change', { bubbles: true })); return [inp.value, inp.getAttribute('aria-invalid'), vsValue.get(c)]; };
    is('typed as an ISO date', put('2026-12-24'), ['24 Dec 2026', null, '2026-12-24']);
    is('typed in words', put('march 5, 2027'), ['5 Mar 2027', null, '2027-03-05']);
    is('a day that is none', put('31 Feb 2027'), ['31 Feb 2027', 'true', '']);
    is('empty again', put(''), ['', null, '']);
    // Times.
    page.innerHTML = '<div class="tlist" aria-label="Time" data-from="09:00" data-to="17:00" data-value="09:30"></div>'; await wait();
    const t = page.querySelector('.tlist'), opts = [...t.children], tl = heard(t);
    is('every 15 minutes', [opts.length, opts[0].textContent, opts.at(-1).textContent, vsValue.get(t), t.getAttribute('role')], [33, '09:00', '17:00', '09:30', 'listbox']);
    opts[2].focus(); key(at(), 'ArrowDown'); key(at(), '1'); key(at(), '4'); is('the keys, and a time that is typed', [vsValue.get(t), at().textContent], ['14:00', '14:00']);
    opts[4].click(); is('a click', [vsValue.get(t), tl.pop()], ['10:00', '10:00']);
    page.innerHTML = '<div class="tlist" data-from="11:00" data-to="13:00" data-step="60" data-clock="12"></div>'; await wait(); is('a 12 hour clock', [...page.firstChild.children].map((o) => o.textContent), ['11:00 AM', '12:00 PM', '1:00 PM']);
  };

  parts.Choice = async (page, is) => {
    const [box] = page.querySelectorAll('.cbx'), sw = page.querySelector('.swi'), group = page.querySelector('[role=radiogroup]'), [a, b] = group.querySelectorAll('.rdo');
    const log = []; ['change'].forEach((n) => page.addEventListener(n, (e) => log.push(e.target.className.split(' ')[0])));
    box.click(); is('a checkbox tells', [box.getAttribute('aria-checked'), log.splice(0)], ['true', ['cbx']]);
    sw.parentElement.click(); is('a switch, by its label', [sw.getAttribute('aria-checked'), log.splice(0)], ['true', ['swi']]);
    is('one radio is in the tab order', [a.tabIndex, b.tabIndex], [0, -1]);
    a.focus(); key(a, 'ArrowDown'); is('the arrows choose', [at() === b, b.getAttribute('aria-checked'), a.getAttribute('aria-checked'), b.tabIndex, log.splice(0).length], [true, 'true', 'false', 0, 1]);
    key(b, 'ArrowRight'); is('and round', at() === a, true); log.length = 0;
    a.click(); is('no news, no change', log.length, 0);
    is('read and set', [vsValue.get(box), vsValue.get(group), (vsValue.set(group, 'Option two'), vsValue.get(group)), log.length], [true, 'Option one', 'Option two', 0]);
  };

  parts.Slider = async (page, is) => {
    const el = page.querySelector('.sld'), log = heard(el), live = heard(el, 'input');
    is('it starts as it is written', vsValue.get(el), 50);
    el.focus(); const go = (k) => { key(el, k); return vsValue.get(el); };
    is('the keys', [go('ArrowRight'), go('ArrowDown'), go('PageUp'), go('PageDown'), go('End'), go('ArrowUp'), go('Home')], [51, 50, 60, 50, 100, 100, 0]);
    is('it tells', [log, live.length], [[51, 50, 60, 50, 100, 0], 6]);
    const r = el.getBoundingClientRect(), x = (p) => ({ clientX: r.left + r.width * p, clientY: r.top + 5 }); log.length = live.length = 0;
    point(el, 'down', x(0.2)); point(document, 'move', x(0.4)); is('a drag tells on its way', [log, live], [[], [20, 40]]); point(document, 'up', x(0.4)); is('and at its end', log, [40]);
    el.setAttribute('aria-valuemin', '-10'); el.setAttribute('aria-valuemax', '10'); el.dataset.step = '0.5'; vsValue.set(el, 0);
    is('its own limits and steps', [el.querySelector('.th').getBoundingClientRect().left - r.left > r.width * 0.4, go('ArrowRight'), go('PageUp'), go('End'), el.getAttribute('aria-valuenow')], [true, 0.5, 5.5, 10, '10']);
    el.setAttribute('aria-disabled', 'true'); is('not in use it stays', go('Home'), 10);
  };

  parts.NumberStepper = async (page, is) => {
    const el = page.querySelector('.num'), [less, more] = el.querySelectorAll('button'), log = heard(el);
    el.dataset.min = '1'; el.dataset.max = '3'; vsValue.set(el, 1);
    is('at its lowest', [less.getAttribute('aria-disabled'), more.getAttribute('aria-disabled')], ['true', null]);
    less.click(); is('it goes no lower', [vsValue.get(el), log.length], [1, 0]);
    more.click(); more.click(); more.click(); is('nor higher', [vsValue.get(el), log, more.getAttribute('aria-disabled')], [3, [2, 3], 'true']);
    el.dataset.max = '500'; el.dataset.step = '50'; vsValue.set(el, 100); more.click(); is('in steps', vsValue.get(el), 150);
    el.dataset.step = '1'; vsValue.set(el, 10); point(more, 'down'); await wait(800); point(more, 'up'); const n = vsValue.get(el); more.dispatchEvent(new MouseEvent('click', { bubbles: true, detail: 1 }));
    is('it repeats while held, and the click after it adds nothing', [n > 12, vsValue.get(el) === n], [true, true]); await wait(200); is('and stops', vsValue.get(el), n);
    key(more, 'ArrowDown'); is('the arrow keys', vsValue.get(el), n - 1);
  };

  parts.Select = async (page, is) => {
    const b = page.querySelector('.sel'), lb = page.querySelector('.lb'), opts = [...lb.querySelectorAll('.opt')], log = heard(b);
    opts[1].dataset.value = 'two'; b.click(); opts[1].click();
    is('its value', [vsValue.get(b), log, lb.hidden], ['two', ['two'], true]);
    vsValue.set(b, 'Option three'); is('set from code', [vsValue.get(b), b.querySelector('span').textContent, opts[2].getAttribute('aria-selected'), log.length], ['Option three', 'Option three', 'true', 1]);
    b.click(); const other = document.createElement('input'); page.append(other); other.focus(); is('it closes when the focus leaves', lb.hidden, true);
  };

  parts.Combobox = async (page, is) => {
    page.style.padding = '20px';
    const el = page.querySelector('.cb7'), inp = el.querySelector('input'), list = el.querySelector('[role=listbox]'), opts = [...list.querySelectorAll('[role=option]')], log = heard(el);
    const shown = () => opts.filter(seen).map((o) => o.querySelector('b').textContent.slice(7)).join(' '), active = () => opts.findIndex((o) => o.id && o.id === inp.getAttribute('aria-activedescendant'));
    is('it is a combobox', [inp.getAttribute('role'), inp.getAttribute('aria-expanded'), inp.getAttribute('aria-controls') === list.id && !!list.id, seen(list)], ['combobox', 'false', true, false]);
    inp.focus(); is('the focus alone opens nothing', seen(list), false);
    key(inp, 'ArrowDown'); is('Down opens it', [shown(), active(), inp.getAttribute('aria-expanded'), at() === inp], ['one two three', 0, 'true', true]);
    is('as wide as its field', Math.round(list.getBoundingClientRect().width), Math.round(inp.closest('.iw').getBoundingClientRect().width));
    type(inp, 't'); is('typing filters', shown(), 'one two three'); type(inp, 'tw'); is('typing filters more', [shown(), active(), list.querySelector('.cb7-i:not([hidden]) mark').textContent], ['two', 1, 'tw']);
    type(inp, 'three OPT'); is('words in any order', [shown(), [...opts[2].querySelectorAll('mark')].map((m) => m.textContent)], ['three', ['Opt', 'three']]);
    type(inp, 'zz'); is('nothing found is said', [shown(), list.querySelector('.cb7-n').textContent, inp.hasAttribute('aria-activedescendant')], ['', 'Nothing found', false]);
    type(inp, 'opt'); key(inp, 'ArrowDown'); key(inp, 'ArrowUp'); key(inp, 'ArrowUp'); is('the arrows go round', active(), 2);
    key(inp, 'Enter'); is('Enter picks', [inp.value, vsValue.get(el), log, seen(list), opts[2].getAttribute('aria-selected')], ['Option three', 'Option three', ['Option three'], false, 'true']);
    key(inp, 'ArrowDown'); is('open again it shows all, on the picked one', [shown(), active(), !!list.querySelector('mark')], ['one two three', 2, false]);
    key(inp, 'Escape'); is('Escape closes it', [seen(list), inp.value], [false, 'Option three']);
    type(inp, 'on'); inp.blur(); document.body.dispatchEvent(new FocusEvent('focusin', { bubbles: true })); await wait(20); is('text that is no option goes back', [inp.value, seen(list)], ['Option three', false]);
    type(inp, ''); inp.blur(); await wait(20); is('no text is no value', [vsValue.get(el), log.length], ['', 2]);
    inp.focus(); point(inp, 'down'); inp.click(); is('a click opens it', seen(list), true); opts[0].dataset.value = '1'; point(opts[0], 'down'); opts[0].click(); is('a click picks', [vsValue.get(el), inp.value, at() === inp], ['1', 'Option one', true]);
    // Several.
    list.setAttribute('aria-multiselectable', 'true'); inp.closest('.iw').classList.add('tags'); vsValue.set(el, []); log.length = 0;
    const chips = () => [...el.querySelectorAll('.chip')].filter((c) => c.style.opacity !== '0').map((c) => c.firstChild.textContent.slice(7));
    key(inp, 'ArrowDown'); key(inp, 'Enter'); key(inp, 'ArrowDown'); key(inp, 'Enter');
    is('several', [chips(), vsValue.get(el), log.length, seen(list), inp.value], [['one', 'two'], ['1', 'Option two'], 2, true, '']);
    key(inp, 'Enter'); is('again takes it out', [chips(), vsValue.get(el)], [['one'], ['1']]);
    el.querySelector('.chip button').click(); await wait(200); is('its button too', [chips(), vsValue.get(el), opts[0].getAttribute('aria-selected')], [[], [], 'false']);
    vsValue.set(el, ['Option two', 'Option three']); key(inp, 'Backspace'); is('Backspace takes the last', vsValue.get(el), ['Option two']);
    // A list that the page makes.
    let asked; el.addEventListener('vs:query', (e) => { asked = e.detail.text; e.preventDefault(); list.innerHTML = '<div class="cb7-i" role="option"><b>Far</b></div>'; }); type(inp, 'q'); await wait(20); is('a page can answer', [asked, seen(list.firstElementChild)], ['q', true]);
  };

  // Everything in one form.
  parts.Form = async (page, is) => {
    const get = async (n) => (await fetch(`/components/${n}/snippet.html`)).text();
    page.innerHTML = `<form><input name="plain" value="x">${await get('Choice')}${await get('Select')}${await get('Slider')}${await get('RangeSlider')}${await get('NumberStepper')}${await get('DatePicker')}${await get('TagInput')}<button name="go" value="1">Send</button></form>`; await wait();
    const form = page.firstChild, $ = (s) => form.querySelector(s), sent = () => [...new FormData(form)].map((p) => p.join('=')).join('&');
    $('.cbx').dataset.name = 'news'; $('.swi').dataset.name = 'auto'; $('[role=radiogroup]').dataset.name = 'pick'; $('.sel').dataset.name = 'list'; $('.sld').dataset.name = 'vol'; $('.rng').dataset.name = 'span'; $('.num').dataset.name = 'seats'; $('.cal').dataset.name = 'day'; $('.iw.tags').dataset.name = 'tags';
    const chips = [...$('.iw.tags').querySelectorAll('.chip')].map((c) => 'tags=' + c.firstChild.textContent.trim()).join('&');
    is('what is off is not sent', sent(), 'plain=x&pick=Option one&list=Option one&vol=50&span=20&span=60&seats=1&' + chips);
    $('.cbx').click(); $('.swi').dataset.value = 'yes'; $('.swi').click(); $('.rdo:not(.on)').click(); $('.num button:last-child').click(); vsValue.set($('.cal'), '2026-12-24'); vsValue.set($('.rng'), [5, 10]);
    is('and what is on is', sent(), 'plain=x&news=on&pick=Option two&auto=yes&list=Option one&vol=50&span=5&span=10&seats=2&day=2026-12-24&' + chips);
    let went; form.addEventListener('submit', (e) => { e.preventDefault(); went = new FormData(form, e.submitter).get('go') + new FormData(form).get('seats'); }); $('button[name=go]').click(); is('with the button', went, '12');
    $('.num').setAttribute('aria-disabled', 'true'); is('not in use it is not sent', /seats/.test(sent()), false); $('.num').removeAttribute('aria-disabled');
    form.reset(); await wait(); is('reset takes them back', sent(), 'plain=x&pick=Option one&list=Option one&vol=50&span=20&span=60&seats=1&' + chips);
  };
})(window.partsCheck);
