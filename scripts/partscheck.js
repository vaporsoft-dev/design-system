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

  parts.PixelCanvas = async (page, is) => {
    const el = page.querySelector('.pxc'), wait = () => new Promise((r) => setTimeout(r, 30));
    // 8 by 4 pixels, on a frame whose size the check knows.
    el.style.cssText = 'width:322px;height:202px;box-sizing:border-box';
    el.querySelector('.pxc-p').innerHTML = '<canvas width="8" height="4"></canvas>';
    await wait(); vsPixels.fit(el);
    const f = () => vsPixels.view(el), round = (n) => Math.round(n * 1000) / 1000;
    is('it fits', [f().zoom, f().scale, f().left, f().top], [1, 40, 0, 20]);
    is('the grid shows', el.classList.contains('lines'), true);
    const log = []; el.addEventListener('vs:stroke', ({ detail: d }) => log.push(d.phase + ' ' + d.x + ',' + d.y));
    const at = (x, y) => { const r = el.getBoundingClientRect(); return { clientX: r.left + 1 + f().left + (x + 0.5) * f().scale, clientY: r.top + 1 + f().top + (y + 0.5) * f().scale }; };
    const point = (kind, x, y, more) => el.dispatchEvent(new PointerEvent('pointer' + kind, { bubbles: true, cancelable: true, pointerId: 1, ...at(x, y), ...more }));
    point('down', 1, 1); point('move', 1, 1); point('move', 2, 1); point('move', 30, 1); point('up', 30, 1);
    is('a stroke visits pixels and stays inside', log.splice(0), ['start 1,1', 'move 2,1', 'move 7,1', 'end 7,1']);
    point('down', 1, -0.4 - 0.5); point('up', 1, 1);
    is('nothing starts beside the picture', log.splice(0), []);
    point('down', 0, 0); key(el, 'Escape'); point('move', 1, 1); point('up', 1, 1);
    is('Esc cancels', log.splice(0), ['start 0,0', 'cancel 0,0']);
    const under = at(6, 1.5);
    for (let i = 0; i < 6; i++) el.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaY: -100, ...under }));
    is('the wheel zooms', round(f().zoom), round(1.25 ** 6));
    const now = at(6, 1.5);
    is('at the pointer', [round(now.clientX - under.clientX), round(now.clientY - under.clientY)], [0, 0]);
    const left = f().left;
    point('down', 1, 1, { button: 1 }); el.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, pointerId: 1, clientX: at(1, 1).clientX + 10, clientY: at(1, 1).clientY })); point('up', 1, 1, { button: 1 });
    is('the middle button pans', [round(f().left - left), log.length], [10, 0]);
    for (let i = 0; i < 40; i++) key(el, '+');
    is('up to 16', f().zoom, 16);
    for (let i = 0; i < 400; i++) key(el, 'ArrowLeft');
    is('it can not be moved away', f().left, 0);
    key(el, '0');
    is('0 fits it again', [f().zoom, f().left, f().top], [1, 0, 20]);
    is('an arrow with nowhere to go is left to the page', key(el, 'ArrowLeft').defaultPrevented, false);
  };

  parts.RangeSlider = async (page, is) => {
    const el = page.querySelector('.rng'), [a, b] = el.querySelectorAll('.th'), now = () => Object.values(vsRange.get(el)), log = [];
    el.addEventListener('vs:range', (e) => log.push([e.detail.start, e.detail.end]));
    const drag = (from, to) => {
      const r = { left: 0, width: 200, top: 0, height: 22 }; el.getBoundingClientRect = () => r;
      const at = (kind, v) => (kind === 'down' ? el : document).dispatchEvent(new PointerEvent('pointer' + kind, { bubbles: true, cancelable: true, pointerId: 1, clientX: v * 2 }));
      at('down', from); at('move', to); at('up', to); return now();
    };
    is('it starts as it is written', now(), [20, 60]);
    is('the nearer end moves', [drag(25, 10), drag(55, 90)], [[10, 60], [10, 90]]);
    is('it stops at the other one', drag(10, 99), [90, 90]);
    is('both at one place: the way it goes decides', [drag(90, 95), (vsRange.set(el, 90, 90), drag(90, 30))], [[90, 95], [30, 90]]);
    a.focus(); key(a, 'ArrowRight'); key(a, 'PageUp'); is('the keys', now(), [41, 90]);
    key(a, 'End'); is('End stops at the other end', now(), [90, 90]);
    el.dataset.step = '25'; vsRange.set(el, 0, 100); key(b, 'ArrowLeft'); is('steps', now(), [0, 75]);
    is('it says so', log.pop(), [0, 75]);
    is('where it shows', [el.style.getPropertyValue('--from'), el.style.getPropertyValue('--v')], ['0%', '75%']);

    // A partial final step must not leave the far edge unreachable.
    el.dataset.step = '30'; key(b, 'End'); is('End at a partial step', now(), [0, 100]);
    key(a, 'End'); is('both thumbs can reach the exact maximum', now(), [100, 100]);
    key(a, 'Home'); is('Home at a partial step', now(), [0, 100]);
    vsRange.set(el, 30, 60); is('drag to far edge', drag(60, 100), [30, 100]);
    for (const thumb of [a, b]) {
      thumb.setAttribute('aria-valuemin', '0.25'); thumb.setAttribute('aria-valuemax', '2.25');
    }
    el.dataset.step = '0.6'; vsRange.set(el, 0.85, 1.45);
    key(a, 'Home'); key(b, 'End'); is('decimal steps with a nonzero minimum', now(), [0.25, 2.25]);

    // API writes describe a pair, not a user move. Accept off-grid values.
    vsRange.set(el, 1.75, 0.75);
    is('sorted API values match the event and paint', [now(), log.at(-1), el.style.getPropertyValue('--from'), el.style.getPropertyValue('--v')], [[0.75, 1.75], [0.75, 1.75], '25%', '50%']);
    vsRange.set(el, -5, 120);
    is('limited API values match the event, fill and ARIA', [now(), log.at(-1), el.style.getPropertyValue('--v'), a.getAttribute('aria-valuenow'), b.getAttribute('aria-valuenow')], [[0.25, 2.25], [0.25, 2.25], '100%', '0.25', '2.25']);
    const count = log.length;
    vsRange.set(el, Infinity, 1); vsRange.set(el, 1, NaN); vsRange.set(el, -5, 120);
    is('invalid or unchanged pair sends no event', [now(), log.length], [[0.25, 2.25], count]);
    for (const thumb of [a, b]) {
      thumb.setAttribute('aria-valuemin', '-9.5'); thumb.setAttribute('aria-valuemax', '0.28');
    }
    el.dataset.step = '3'; vsRange.set(el, -9.5, -3.5);
    is('the rail edge maps to the exact decimal endpoint', drag(60, 100), [-9.5, 0.28]);
  };

  parts.SizeField = async (page, is) => {
    const el = page.querySelector('.szf'), [w, h] = el.querySelectorAll('input'), now = () => [+w.value, +h.value], put = (f, v) => { type(f, String(v)); return now(); };
    is('the height follows', put(w, 128), [128, 96]);
    is('typing digit by digit', ['1', '19', '192', '1920'].map((v) => put(w, v)).pop(), [1920, 1440]);
    is('within the longest side', put(h, 99999), [16384, 12288]);
    type(w, ''); w.dispatchEvent(new FocusEvent('focusout', { bubbles: true })); is('an empty field comes back', now(), [16384, 12288]);
    el.querySelector('button').click();
    is('not linked', put(w, 10), [10, 12288]);
    put(h, 20); el.querySelector('button').click();
    let told; el.addEventListener('vs:size', (e) => { told = e.detail; });
    is('linked again with the new ratio', [put(h, 40), told], [[20, 40], { width: 20, height: 40 }]);
    const reset = (width, height) => { w.value = width; h.value = height; vsSize.refresh(el); };
    const clearAndLeave = (f) => { type(f, ''); f.dispatchEvent(new FocusEvent('focusout', { bubbles: true })); };
    const pairAndEvent = (label, f, input, width, height) => {
      told = null;
      is(label, [put(f, input), told], [[width, height], { width, height }]);
    };
    reset(64, 48);
    pairAndEvent('an even half pixel rounds down as in XAML', w, 6, 6, 4);
    told = null; clearAndLeave(w);
    is('clearing restores the accepted width without committing a different size', [now(), told], [[6, 4], null]);
    pairAndEvent('an odd half pixel rounds up', w, 2, 2, 2);
    reset(48, 64);
    pairAndEvent('editing height uses the same rounding', h, 6, 4, 6);
    clearAndLeave(h); is('the accepted height comes back exactly', now(), [4, 6]);
    h.max = '80'; reset(20, 40);
    pairAndEvent('the height limit constrains linked width', w, 100, 40, 80);
    el.querySelector('button').click();
    pairAndEvent('typing unlinked height respects its own limit', h, 200, 40, 80);
    w.max = '30'; pairAndEvent('typing unlinked width respects its own limit', w, 60, 30, 80);
    el.querySelector('button').click();
    pairAndEvent('relink captures the new ratio', h, 40, 15, 40);
    w.max = '20'; pairAndEvent('the width limit constrains linked height', h, 80, 20, 53);
  };

  parts.ColorPicker = async (page, is) => {
    const el = page.querySelector('.cp'), hex = el.querySelector('.iw input'), sq = el.querySelector('.cp-sq'), hue = el.querySelector('.cp-hue'), saved = () => [...el.querySelectorAll('.cp-sw>*')].length, log = [];
    el.addEventListener('vs:color', (e) => log.push(e.detail.hex));
    hex.focus(); type(hex, '#12GG99'); is('a wrong hex changes nothing', [vsColor.get(el), log.length], ['#A11F31', 0]);
    type(hex, '#0000ff'); is('a right one works while typing', [vsColor.get(el), hex.value], ['#0000FF', '#0000ff']);
    key(hex, 'Enter'); is('Enter writes it out', hex.value, '#0000FF');
    for (let i = 0; i < 10; i++) key(sq, 'ArrowDown', { shiftKey: true });
    is('black', vsColor.get(el), '#000000');
    for (let i = 0; i < 10; i++) key(sq, 'ArrowUp', { shiftKey: true });
    is('keeps its hue', vsColor.get(el), '#0000FF');
    for (let i = 0; i < 12; i++) key(hue, 'ArrowLeft', { shiftKey: true });
    is('the strip', [vsColor.get(el), hue.getAttribute('aria-valuenow')], ['#00FF00', '120']);
    const n = saved(), keep = el.querySelector('[data-keep]');
    keep.click(); is('kept', [saved(), keep.getAttribute('aria-label')], [n + 1, 'Remove this color']);
    keep.click(); is('taken out', [saved(), vsColor.get(el)], [n, '#00FF00']);
    el.querySelector('.cp-sw button').click(); is('a saved one', [vsColor.get(el), hex.value, log.pop()], ['#A11F31', '#A11F31', '#A11F31']);
  };

  // Drags the row that holds from to a share of the row to, down from its top. Rows get a place of their own where the page has no layout.
  const dragRow = (list, from, to, part, end) => {
    const rows = [...list.children].filter((r) => !r.hidden), h = 28;
    if (!list.getBoundingClientRect().height) { list.getBoundingClientRect = () => ({ left: 0, right: 200, top: 0, bottom: h * rows.length, width: 200, height: h * rows.length }); rows.forEach((r, i) => { r.getBoundingClientRect = () => ({ left: 0, right: 200, top: h * i, bottom: h * (i + 1), width: 200, height: h }); }); }
    const a = from.getBoundingClientRect(), b = to.getBoundingClientRect(), grip = from.querySelector('[data-grip]') || from;
    const at = (kind, y, x = b.left + 40) => (kind === 'down' ? grip : document).dispatchEvent(new PointerEvent('pointer' + kind, { bubbles: true, cancelable: true, pointerId: 1, clientX: x, clientY: y }));
    at('down', a.top + a.height / 2); at('move', b.top + b.height * part);
    if (end) end(); else at('up', b.top + b.height * part);
    return at;
  };

  parts.Reorder = async (page, is) => {
    const list = page.querySelector('.lst'), order = () => [...list.children].map((r) => r.textContent.trim()[0] + (r.textContent.trim()[1] || '')).join(' '), row = (i) => list.children[i], log = [];
    const drag = (i, j, part, end) => { [...list.children].concat(list).forEach((r) => { delete r.getBoundingClientRect; }); return dragRow(list, row(i), row(j), part, end); };
    list.addEventListener('vs:move', (e) => log.push([e.detail.from, e.detail.to]));
    is('it starts', order(), 'Ba Bo Ha');
    drag(0, 1, 0.8); is('down', order(), 'Bo Ba Ha');
    drag(2, 0, 0.2); is('up', order(), 'Ha Bo Ba');
    drag(0, 1, 0.2); is('back at its place', [order(), log.length], ['Ha Bo Ba', 2]);
    let shown;
    drag(0, 2, 0.8, () => { shown = !!document.querySelector('body>.ro-line'); key(document.body, 'Escape'); });
    is('Esc cancels', [shown, !!document.querySelector('.ro-line'), order()], [true, false, 'Ha Bo Ba']);
    const at = drag(0, 2, 0.8, () => {}); at('move', 9000); at('up', 9000); is('letting go outside cancels', order(), 'Ha Bo Ba');
    const grip = row(0).querySelector('.grip'); grip.focus();
    key(grip, 'ArrowDown', { altKey: true }); key(grip, 'ArrowDown', { altKey: true }); key(grip, 'ArrowDown', { altKey: true });
    is('the keys', [order(), document.activeElement === grip, log.slice(2)], ['Bo Ba Ha', true, [[0, 1], [1, 2]]]);
    row(0).dataset.fixed = ''; drag(0, 2, 0.8); is('one that stays', order(), 'Bo Ba Ha'); delete row(0).dataset.fixed;
    list.addEventListener('vs:move', (e) => e.preventDefault(), { once: true });
    drag(0, 2, 0.8); is('an app can do it itself', [order(), log.pop()], ['Bo Ba Ha', [0, 2]]);
  };

  parts.TreeView = async (page, is) => {
    const el = page.querySelector('.tree'), rows = () => [...el.querySelectorAll('.tr')], seen = () => rows().filter((r) => !r.hidden).length, [top, inner, file] = rows(), now = () => rows().indexOf(document.activeElement);
    is('one row is in the tab order', rows().map((r) => r.tabIndex), [0, -1, -1]);
    top.focus(); key(top, 'ArrowDown'); is('Down selects', [now(), inner.classList.contains('is-sel')], [1, true]);
    key(inner, 'End'); key(file, 'ArrowLeft'); is('Left goes to the parent', now(), 0);
    key(top, 'ArrowLeft'); is('and closes it', [seen(), top.getAttribute('aria-expanded')], [1, 'false']);
    top.querySelector('.cv').dispatchEvent(new MouseEvent('click', { bubbles: true })); is('the chevron opens it', seen(), 3);
    key(top, 'ArrowRight'); is('Right goes in', now(), 1);
    // A folder moves with what is in it.
    el.dataset.reorder = '';
    el.insertAdjacentHTML('beforeend', '<div class="tr" role="treeitem" aria-level="1" tabindex="-1">Last</div>');
    top.focus(); key(top, 'ArrowDown', { altKey: true }); is('a folder moves', rows().map((r) => r.textContent.trim()), ['Last', 'Folder', 'Folder', 'Name']);
    file.focus(); key(file, 'ArrowUp', { altKey: true }); key(file, 'ArrowUp', { altKey: true }); is('a row stays in its parent', rows().map((r) => r.textContent.trim()), ['Last', 'Folder', 'Name', 'Folder']);
  };

  parts.SplitPane = async (page, is) => {
    const el = page.querySelector('.spl'), hd = el.querySelector('.hd'), log = [];
    el.addEventListener('vs:split', (e) => log.push(Math.round(e.detail.at)));
    vsSplit.set(el, 50); is('half', [log.pop(), hd.getAttribute('aria-valuenow')], [50, '50']);
    key(hd, 'ArrowRight'); is('the keys', log.pop() > 50, true);
    key(hd, 'Home'); is('Home shuts the first pane', log.pop(), 0);
    key(hd, 'End'); is('End the second', log.pop(), 100);
  };

  parts.Gallery = async (page, is) => {
    const el = page.querySelector('.gal'), tile = el.querySelector('.gal-t'), log = [], now = () => [...el.children].indexOf(document.activeElement);
    // Eleven tiles on lines of four.
    el.style.cssText = 'width:432px;--tile:100px;--gap:8px'; el.append(...Array.from({ length: 8 }, () => { const t = tile.cloneNode(true); t.tabIndex = -1; return t; }));
    if (!el.getBoundingClientRect().width) [...el.children].forEach((t, i) => Object.defineProperty(t, 'offsetTop', { value: Math.floor(i / 4) * 108 }));
    else is('four fit', [...el.children].filter((t) => t.offsetTop === tile.offsetTop).length, 4);
    el.addEventListener('vs:open', (e) => log.push([...el.children].indexOf(e.detail.item)));
    is('the chosen one is in the tab order', [...el.children].findIndex((t) => t.tabIndex === 0), 1);
    el.children[2].click(); is('a click chooses', [now(), el.querySelectorAll('[aria-selected=true]').length], [2, 1]);
    const go = (...keys) => { keys.forEach((k) => key(document.activeElement, k)); return now(); };
    is('the arrows', [go('ArrowDown'), go('ArrowRight'), go('ArrowDown'), go('ArrowDown')], [6, 7, 10, 10]);
    is('up and the ends', [go('ArrowUp'), go('End'), go('Home'), go('ArrowUp')], [6, 10, 0, 0]);
    go('Enter'); is('Enter opens', log, [0]);
    // Multiple selection is opt-in: arrows move focus; Space toggles and Enter opens.
    el.setAttribute('aria-multiselectable', 'true');
    const selected = () => [...el.children].flatMap((t, i) => t.getAttribute('aria-selected') === 'true' ? [i] : []);
    el.children[3].click(); is('click adds without clearing', selected(), [0, 3]);
    go('ArrowRight'); is('multiple focus without selection', [now(), selected()], [4, [0, 3]]);
    go(' '); is('Space toggles', selected(), [0, 3, 4]);
    go('Enter'); is('Enter activates without changing the selection', [log.at(-1), selected()], [4, [0, 3, 4]]);
    el.children[3].hidden = true; el.children[5].hidden = true;
    await new Promise((r) => setTimeout(r));
    is('navigation skips filtered tiles', go('ArrowRight'), 6);
    go(' '); el.children[3].hidden = false;
    is('filtering preserves membership', selected(), [0, 3, 4, 6]);
    el.children[3].click(); is('click removes a selected tile', selected(), [0, 4, 6]);
    el.children[3].hidden = true; await new Promise((r) => setTimeout(r));
    is('filtering the tab stop keeps the list reachable', [...el.children].filter((t) => !t.hidden && t.tabIndex === 0).length, 1);
    el.children[3].hidden = el.children[5].hidden = false;
    el.children[1].setAttribute('aria-disabled', 'true');
    el.children[4].click();
    is('unavailable tiles still occupy their grid column', [go('ArrowDown'), go('ArrowUp')], [8, 4]);
    el.children[1].click(); is('disabled tile ignores a click', now(), 4);

  };

  parts.ViewFrame = async (page, is) => {
    const el = page.querySelector('.vwf'), v = el.querySelector('.vwf-v'), r = (n) => Math.round(n * 1000) / 1000, look = () => { const c = vsView.get(el); return [r(c.yaw), r(c.pitch), r(c.zoom), r(c.x), r(c.y)]; }, log = [];
    el.addEventListener('vs:camera', (e) => log.push(e.detail.yaw));
    if (!v.clientHeight) Object.defineProperty(v, 'clientHeight', { value: 200 });
    const drag = (dx, dy, more) => { v.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, cancelable: true, pointerId: 1, clientX: 50, clientY: 50, ...more })); ['move', 'up'].forEach((k) => document.dispatchEvent(new PointerEvent('pointer' + k, { bubbles: true, pointerId: 1, clientX: 50 + dx, clientY: 50 + dy }))); };
    is('it starts as it is written', [look(), el.style.getPropertyValue('--yaw')], [[30, 20, 1, 0, 0], '30']);
    drag(20, 40); is('a drag turns', look(), [21, 38, 1, 0, 0]);
    drag(v.clientHeight / 4, 0, { button: 2 }); is('the right button moves', look(), [21, 38, 1, 0.25, 0]);
    drag(0, 9999); is('not over the top', look()[1], 89);
    key(v, 'Home'); is('Home goes back', look(), [30, 20, 1, 0, 0]);
    key(v, 'ArrowLeft'); key(v, 'ArrowLeft'); key(v, 'ArrowLeft'); key(v, 'ArrowUp'); key(v, '+'); is('the keys', look(), [345, 35, 1.1, 0, 0]);
    const at = v.getBoundingClientRect();
    v.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaY: -100, clientX: at.left + at.width / 2, clientY: at.top + at.height / 2 })); is('the wheel', look()[2], 1.21);
    is('the sides', ['back', 'side', 'top', 'front'].map((n) => { el.querySelector(`[data-view=${n}]`).click(); return look().slice(0, 2); }), [[180, 0], [90, 0], [0, 89], [0, 0]]);
    const turn = el.querySelector('[data-view=turn]'), n = log.length; turn.click(); is('the turntable is on', turn.getAttribute('aria-pressed'), 'true');
    await new Promise((done) => setTimeout(done, 200)); is('it turns', log.length > n && look()[0] > 0, true);
    el.style.display = 'none'; const was = look()[0]; await new Promise((done) => setTimeout(done, 100)); if (el.ownerDocument.defaultView.chrome || !/jsdom/.test(navigator.userAgent)) is('hidden it stands still', Math.abs(look()[0] - was) < 1, true); el.style.display = '';
    turn.click(); is('and off', turn.getAttribute('aria-pressed'), 'false');
  };

  parts.ChoiceCards = async (page, is) => {
    const el = page.querySelector('.chc'), [a, b] = el.querySelectorAll('input');
    b.click(); is('one at a time', [a.checked, b.checked], [false, true]);
    el.querySelector('label').click(); is('the whole card chooses', [a.checked, b.checked], [true, false]);
    el.style.width = '200px'; const [x, y] = [...el.children].map((c) => c.getBoundingClientRect());
    if (x.width) is('below each other with less room', [x.left === y.left, x.width], [true, 200]);
  };

  parts.PackageCard = async (page, is) => {
    const el = page.querySelector('.pkc'), list = el.querySelector('.pkc-p'), seen = () => [...list.children].filter((li) => !li.hidden).map((li) => li.querySelector('span').textContent), wait = () => new Promise((r) => setTimeout(r, 40));
    list.innerHTML = Array.from({ length: 11 }, (_, i) => `<li><span>${i}.png</span><small>1</small></li>`).join(''); await wait();
    is('each part has an icon', list.querySelectorAll('li>svg').length, 11);
    for (const width of [220, 420, 700, 1000]) {
      el.style.width = width + 'px'; await wait();
      const all = [], back = el.querySelector('.pkc-g .ib2'), next = el.querySelector('.pkc-g .ib2:last-child');
      while (back && !back.disabled) back.click();
      all.push(...seen()); for (let i = 0; next && !next.disabled && i < 20; i++) { next.click(); all.push(...seen()); }
      is('all parts once at ' + width, all, Array.from({ length: 11 }, (_, i) => i + '.png'));
      if (next) is('and it counts them', el.querySelector('.pkc-g i').textContent.split(' / ').map(Number).every((n, i, both) => n === both[0]), true);
    }
    while (list.children.length > 2) list.lastChild.remove(); await wait();
    is('few parts have no pages', [seen().length, el.querySelector('.pkc-g').hidden], [2, true]);
  };

  parts.CompareView = async (page, is) => {
    const el = page.querySelector('.cmpv'), rows = () => [...el.querySelectorAll('tbody tr')].map((r) => (r.className || '=') + ' ' + r.children[1].textContent), seen = () => [...el.querySelectorAll('tbody tr')].filter((r) => getComputedStyle(r).display !== 'none').length, count = () => el.querySelector('[role=status]').textContent;
    is('it counts what is written', count(), '2 changed');
    const a = { cpu: 8, ram: 16, gpu: 'none', disk: 512 }, b = [['disk', 1024], ['fan', 2], ['cpu', 8], ['ram', 16]];
    vsCompare.show(el, a, b); is('in any order', [rows(), count()], [['chg disk', 'add fan', '= cpu', '= ram', 'del gpu'], '1 changed, 1 added, 1 removed']);
    is('all of them show', seen(), 5);
    const sw = el.querySelector('[role=switch]'); sw.click(); is('only changes', [el.classList.contains('only'), sw.getAttribute('aria-checked')], [true, 'true']);
    if (document.styleSheets.length) is('the rest is hidden', seen(), 3);
    sw.click(); is('and back', seen(), 5);
    is('gone at the start, and a name twice', vsCompare.of([['x', 1], ['n', 1], ['n', 2]], [['n', 1], ['n', 3], ['n', 4]]).map((r) => r.change + r.name), ['delx', 'n', 'chgn', 'addn']);
    vsCompare.show(el, a, a); is('no differences', count(), 'No differences');
  };

  parts.TipPanel = async (page, is) => {
    const el = page.querySelector('.tipp'), own = el.elements.own, send = el.querySelector('[type=submit]'), on = () => [...el.querySelectorAll('.amt button')].findIndex((b) => b.getAttribute('aria-pressed') === 'true'), sent = [], go = () => el.dispatchEvent(new SubmitEvent('submit', { bubbles: true, cancelable: true }));
    el.addEventListener('vs:tip', (e) => sent.push([e.detail.amount, e.detail.message]));
    is('it starts with an amount', [send.textContent, send.disabled, on()], ['Tip $4', false, 1]);
    for (const wrong of ['0', '600', '1.234', 'x', '-3']) { type(own, wrong); is('wrong: ' + wrong, [send.textContent, send.disabled, on(), own.getAttribute('aria-invalid')], ['Tip', true, -1, 'true']); go(); }
    is('it says what is right', el.querySelector('.f-err').textContent, 'From $1 to $500.');
    type(own, '12,50'); el.elements.message.value = ' Thanks! '; is('an own amount', [send.textContent, send.disabled, el.querySelector('.f-err').hidden], ['Tip $12.50', false, true]); go();
    el.querySelectorAll('.amt button')[2].click(); is('a set one takes its place', [send.textContent, own.value, on()], ['Tip $8', '', 2]);
    el.setAttribute('aria-busy', 'true'); await new Promise((r) => setTimeout(r)); is('it waits', send.disabled, true); go();
    is('only right ones went out', sent, [[12.5, 'Thanks!']]);
  };

  parts.LockedContent = async (page, is) => {
    const el = page.querySelector('.lckd'), box = el.querySelector('.lckd-c'); box.innerHTML = '<button type="button">Secret</button>';
    const secret = box.firstChild, takes = () => { secret.focus(); const got = document.activeElement === secret; secret.blur(); return got; }, real = 'inert' in HTMLElement.prototype;
    if (real) is('locked it takes no focus', [box.inert, takes()], [true, false]);
    vsLock.set(el, false); is('open it does', [takes(), el.classList.contains('is-locked')], [true, false]);
    secret.focus(); vsLock.set(el, true); is('locked again the focus is gone', document.activeElement === secret, false);
  };

  parts.ChromeParts = async (page, is) => {
    const bar = page.querySelector('.vc'), more = bar.querySelector('.vc-more'), $ = (s) => bar.querySelector(s), heard = [], wait = () => new Promise((r) => setTimeout(r, 60)), frame = document.createElement('div');
    frame.className = 'vw'; frame.setAttribute('data-vw-resize', ''); bar.before(frame); frame.append(bar);
    frame.insertAdjacentHTML('beforeend', '<div class="vw-body"><div data-vw-side>Side</div></div>');
    bar.querySelector('.vc-ctl').insertAdjacentHTML('beforebegin', '<button class="vc-k" type="button" aria-label="Side panel" data-vw-panel aria-pressed="true"></button><div class="vc-mw"><button class="vc-b" type="button" data-act="snap" aria-label="Snap layouts" aria-haspopup="menu" aria-expanded="false"></button><div class="mnu vc-snap at-end" role="menu"><div><button type="button" role="menuitem" aria-label="Left half" style="--x:0;--y:0;--w:.5;--h:1"></button><button type="button" role="menuitem" aria-label="Right half" style="--x:.5;--y:0;--w:.5;--h:1"></button></div></div></div>');
    frame.addEventListener('vs:window', (e) => { heard.push([e.detail.action, e.detail.zone]); e.preventDefault(); });
    const lock = $('.vc-tk'); lock.click(); is('the switch turns', lock.getAttribute('aria-pressed'), 'true'); lock.click();
    const side = $('[data-vw-panel]'); side.click(); is('the side panel goes', [side.getAttribute('aria-pressed'), frame.classList.contains('no-side')], ['false', true]); side.click();
    const snap = $('[data-act=snap]'), at = () => document.activeElement.getAttribute('aria-label');
    snap.focus(); key(snap, 'ArrowDown'); is('a menu opens from the keyboard', [snap.getAttribute('aria-expanded'), at()], ['true', 'Left half']);
    key(document.activeElement, 'ArrowDown'); is('the arrows move in it', at(), 'Right half');
    key(document.activeElement, 'Escape'); is('Escape closes it', [snap.getAttribute('aria-expanded'), at()], ['false', 'Snap layouts']);
    snap.click(); document.activeElement.blur(); bar.querySelectorAll('.vc-snap button')[1].click();
    is('a place is sent', [heard.pop(), snap.getAttribute('aria-expanded')], [['snap', { x: 0.5, y: 0, w: 0.5, h: 1 }], 'false']);
    if (!bar.clientWidth) return;
    const seen = (s) => [...bar.querySelectorAll(s)].some((el) => el.offsetWidth > 0), fits = () => bar.scrollWidth <= bar.clientWidth + 1;
    frame.style.width = '1200px'; await wait(); is('with room all parts show', [seen('.vc-loom'), seen('.vc-path'), seen('.vc-more')], [true, true, false]);
    for (const width of [700, 480, 340, 260]) { frame.style.width = width + 'px'; await wait(); is('it fits in ' + width, [fits(), seen('[data-act=close]')], [true, true]); }
    is('the rest is under More', seen('.vc-more'), true);
    more.firstElementChild.click(); const lines = [...more.querySelectorAll('.mi')], line = lines.find((l) => l.textContent === 'Read-only');
    is('each once', lines.length, new Set(lines.map((l) => l.textContent)).size); line.click();
    is('a line does what the key does', [lock.getAttribute('aria-pressed'), more.firstElementChild.getAttribute('aria-expanded')], ['true', 'false']);
    frame.style.width = '1200px'; await wait(); is('and back with more room', [seen('.vc-path'), seen('.vc-more')], [true, false]);
  };

  // Every chrome with every part, as a person sets them in the window explorer of Storybook.
  parts.WindowExplorer = async (page, is) => {
    document.head.insertAdjacentHTML('beforeend', '<link rel="stylesheet" href="/stories/window-explorer.css">');
    const [{ mountExplorer }, { CHROMES, STATES }, { PARTS }, glyphs] = await Promise.all([import('/stories/window-explorer.js'), import('/scripts/windows/chromes.js'), import('/scripts/windows/parts.js'), fetch('/scripts/windows/glyphs.json').then((r) => r.json())]);
    mountExplorer(page, glyphs);
    const press = async (name) => { [...page.querySelectorAll('.vwx button')].find((b) => b.textContent === String(name)).click(); await new Promise((r) => setTimeout(r, 60)); };
    const box = (name, state) => [...page.querySelectorAll('.vwx-check')].filter((l) => l.textContent === name).at(state ? -1 : 0).firstElementChild, stage = page.querySelector('.vwx-stage'), code = page.querySelector('.vwx-code pre');
    const seen = (el) => !!el && el.offsetWidth > 0, bars = () => [...stage.querySelectorAll('.vw > .vc:not(.vc--spine)')];
    is('it offers every chrome', page.querySelectorAll('.vwx-seg')[0].children.length, Object.keys(CHROMES).length + 1);
    await press('All');
    for (const part of Object.values(PARTS)) is(`${part.name} is on`, box(part.name).checked, true);
    for (const { name } of Object.values(CHROMES)) {
      await press(name);
      is(`${name} writes its code`, code.textContent.includes('<div class="vw'), true);
      for (const width of [1400, 640, 360]) {
        await press(width);
        for (const bar of bars()) {
          is(`${name} fits in ${width}`, bar.scrollWidth <= bar.clientWidth + 1, true);
          is(`${name} can be closed at ${width}`, seen(bar.querySelector('[data-act=close]')), true);
        }
        const more = seen(stage.querySelector('.vc-more'));
        for (const part of Object.values(PARTS)) if (!more) is(`${name} shows ${part.name} at ${width}`, seen(stage.querySelector(part.mark)), true);
      }
    }
    await press('None'); await press(960);
    for (const [cls, [title]] of Object.entries(STATES)) { box(title, true).click(); is(`${title} shows`, !!stage.querySelector(`.vw.${cls}`) || cls === 'no-side', true); box(title, true).click(); }
    await press('Compare'); is('all chromes stand below each other', bars().length, Object.keys(CHROMES).length);
    await press('Avalonia, WPF, WinUI 3'); is('and write their XAML', code.textContent.split('<vs:AppWindow ').length - 1, Object.keys(CHROMES).length);
  };
})(window.partsCheck);
