// More of window.partsCheck (scripts/partscheck.js): the parts that open over the page.
(function (parts) {
  const at = () => document.activeElement, wait = (ms = 0) => new Promise((r) => setTimeout(r, ms));
  const key = (el, k, more) => { const e = new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true, ...more }); el.dispatchEvent(e); return e; };
  const press = (el) => el.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, cancelable: true, pointerId: 1 }));
  const click = (el, detail = 1) => { press(el); el.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail })); };
  const over = (el, from) => { if (from) from.dispatchEvent(new PointerEvent('pointerout', { bubbles: true, pointerType: 'mouse', relatedTarget: el })); el.dispatchEvent(new PointerEvent('pointerover', { bubbles: true, pointerType: 'mouse', relatedTarget: from })); };
  const seen = (el) => !!el && el.getClientRects().length > 0;
  const box = (el) => el.getBoundingClientRect(), inside = (el) => { const r = box(el); return r.left >= 0 && r.top >= 0 && r.right <= innerWidth && r.bottom <= innerHeight; };

  parts.Menu = async (page, is) => {
    page.style.padding = '20px';
    const opener = page.querySelector('[aria-haspopup=menu]'), menu = page.querySelector('.mnu'), items = [...menu.querySelectorAll('.mi')], heard = [];
    is('it starts closed', [seen(menu), opener.getAttribute('aria-expanded')], [false, 'false']);
    items.forEach((m) => m.addEventListener('click', () => heard.push(m.firstElementChild.nextSibling.textContent.trim() + ' ' + (at() === opener))));
    click(opener);
    is('a click opens it', [seen(menu), opener.getAttribute('aria-expanded'), at() === menu], [true, 'true', true]);
    is('below its button', [box(menu).top >= box(opener).bottom, Math.round(box(menu).left - box(opener).left)], [true, 0]);
    key(menu, 'ArrowDown'); is('Down goes to the first line', at() === items[0], true);
    key(at(), 'ArrowUp'); is('and round', at() === items.at(-1), true);
    key(at(), 'Home'); key(at(), 'o'); is('a letter jumps', at() === items[1], true);
    key(at(), 'Enter'); is('Enter does it, with the focus back at the button', [heard, seen(menu), at() === opener], [['Open true'], false, true]);
    click(opener, 0); is('from the keyboard it starts on the first line', at() === items[0], true);
    is('Escape is taken', key(at(), 'Escape').defaultPrevented, true);
    is('Escape closes it', [seen(menu), at() === opener], [false, true]);
    key(opener, 'ArrowUp'); is('Up opens it at the end', at() === items.at(-1), true);
    press(document.body); is('a press elsewhere closes it', [seen(menu), opener.getAttribute('aria-expanded')], [false, 'false']);
    click(opener); click(opener); is('its button closes it too', seen(menu), false);
    items[1].setAttribute('aria-disabled', 'true'); click(opener); click(items[1]);
    is('an unavailable line does nothing', [heard.length, seen(menu)], [1, true]);
    key(menu, 'ArrowDown'); key(at(), 'ArrowDown'); is('and is passed over', at() === items[2], true);
    key(at(), 'Tab'); is('Tab leaves', seen(menu), false);
    // Checks and a menu in the menu.
    menu.insertAdjacentHTML('beforeend', '<div class="mi" role="menuitemcheckbox" aria-checked="false" tabindex="-1"><span class="ckx"></span>Grid</div><div class="mi" role="menuitem" aria-haspopup="menu" aria-expanded="false" tabindex="-1">Export<span class="cv"></span></div><div class="mnu" role="menu" hidden><div class="mi" role="menuitem" tabindex="-1">PNG</div></div>');
    const grid = menu.querySelector('[role=menuitemcheckbox]'), more = menu.querySelector('[aria-haspopup]'), sub = menu.querySelector('.mnu');
    let told = 0; grid.addEventListener('change', () => { told++; });
    click(opener); click(grid); is('a check turns', [grid.getAttribute('aria-checked'), told, !!grid.querySelector('.ckx svg')], ['true', 1, true]);
    click(opener); more.focus(); key(more, 'ArrowRight'); is('Right opens the next one', [seen(sub), at() === sub.firstElementChild, box(sub).left >= box(menu).right - 8], [true, true, true]);
    key(at(), 'ArrowLeft'); is('Left goes back', [seen(sub), at() === more, seen(menu)], [false, true, true]);
    key(more, 'Enter'); let png = 0; sub.firstElementChild.addEventListener('click', () => { png++; }); key(at(), 'Enter');
    is('a line in it closes all', [png, seen(sub), seen(menu), at() === opener], [1, false, false, true]);
    // At the pointer.
    page.insertAdjacentHTML('beforeend', '<div id="area" tabindex="0" data-menu="there" style="height:100px"><b>Row</b></div>'); menu.id = 'there';
    const area = page.querySelector('#area'); let row; area.addEventListener('vs:menu', (e) => { row = e.detail.target.tagName; });
    area.focus();
    const e = new MouseEvent('contextmenu', { bubbles: true, cancelable: true, button: 2, clientX: 200, clientY: 300 }); area.firstChild.dispatchEvent(e);
    is('the other button opens it there', [e.defaultPrevented, seen(menu), Math.round(box(menu).left), Math.round(box(menu).top), row], [true, true, 200, 300, 'B']);
    key(at(), 'Escape'); is('and the focus goes back', at() === area, true);
    area.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true, clientX: innerWidth - 5, clientY: innerHeight - 5 }));
    is('it stays in the window', inside(menu), true); key(at(), 'Escape');
    opener.style.cssText = 'position:fixed;left:0;bottom:0'; click(opener); is('it opens upwards at the foot', box(menu).bottom <= box(opener).top, true);
  };

  parts.Popover = async (page, is) => {
    const opener = page.querySelector('[aria-haspopup=dialog]'), pop = page.querySelector('.pop');
    pop.insertAdjacentHTML('beforeend', '<button type="button">One</button><button type="button" data-close>Close</button>');
    const [one, shut] = pop.querySelectorAll('button');
    is('it starts closed', seen(pop), false);
    click(opener); is('a click opens it', [seen(pop), opener.getAttribute('aria-expanded'), at() === one, box(pop).top >= box(opener).bottom], [true, 'true', true, true]);
    click(one); is('a click in it keeps it', seen(pop), true);
    key(one, 'Escape'); is('Escape closes it', [seen(pop), at() === opener], [false, true]);
    click(opener); click(shut); is('data-close closes it', [seen(pop), at() === opener], [false, true]);
    click(opener); press(document.body); is('a press elsewhere closes it', seen(pop), false);
    const other = document.createElement('input'); page.append(other);
    click(opener); other.focus(); await wait(); is('it closes when the focus leaves', [seen(pop), at() === other], [false, true]);
    // The pointer of the panel stays at the button when the panel has to move.
    opener.style.cssText = 'position:fixed;right:0;top:40px'; click(opener);
    is('it stays in the window', inside(pop), true);
    const tip = box(pop).left + parseFloat(getComputedStyle(pop, '::before').left) + 5, b = box(opener);
    is('its pointer is at the button', tip > b.left && tip < b.right, true);
    key(at(), 'Escape');
  };

  parts.Drawer = async (page, is) => {
    const opener = page.querySelector('[aria-haspopup=dialog]'), drw = page.querySelector('dialog.drw'), pn = drw.querySelector('.pn');
    is('it starts closed', seen(drw), false);
    opener.focus(); click(opener);
    is('a click opens it', [drw.matches(':modal'), drw.contains(at()), opener.getAttribute('aria-expanded')], [true, true, 'true']);
    await wait(500);
    is('at the right edge, over all of the height', [Math.round(box(pn).right), Math.round(box(pn).top), Math.round(box(pn).height)], [document.documentElement.clientWidth, 0, innerHeight]);
    press(pn); is('a press in it keeps it', drw.open, true);
    press(drw.querySelector('.bk')); await wait(50); is('a press on the scrim closes it', [drw.open, at() === opener, opener.getAttribute('aria-expanded')], [false, true, 'false']);
    click(opener); click(drw.querySelector('[aria-label=Close]')); is('its close button', drw.open, false); await wait(50);
    const answer = vsDialog.open(drw); click(drw.querySelector('.btn.p')); is('a button with a value answers', await answer, 'save');
  };

  parts.Tooltip = async (page, is) => {
    page.insertAdjacentHTML('beforeend', '<button data-tip="Label" aria-label="Copy">x</button>');
    const b = page.querySelector('[data-tip]'), tip = () => [...document.querySelectorAll('.tip')].find(seen);
    over(b); await wait(300); is('not at once', !!tip(), false);
    await wait(300); is('after half a second', [tip()?.textContent, box(tip()).bottom <= box(b).top || box(tip()).top >= box(b).bottom], ['Label', true]);
    is('it describes its button', document.getElementById(b.getAttribute('aria-describedby')) === tip(), true);
    const t = tip(); over(t, b); await wait(250); is('it stays under the pointer', seen(t), true);
    over(document.body, t); await wait(250); is('and goes', [!!tip(), b.hasAttribute('aria-describedby')], [false, false]);
    over(b, document.body); await wait(600); key(document.body, 'Escape'); is('Escape hides it', !!tip(), false); over(document.body, b);
    b.dataset.tipKeys = 'Ctrl K'; over(b, document.body); await wait(600); is('the keys', [...tip().querySelectorAll('.kbd')].map((k) => k.textContent), ['Ctrl', 'K']);
    press(b); is('a press hides it', !!tip(), false);
    over(document.body, b);
    b.dispatchEvent(new PointerEvent('pointerover', { bubbles: true, pointerType: 'touch' })); await wait(600); is('a finger shows none', !!tip(), false);
    // One of your own.
    const own = page.querySelector('button'); over(own, document.body); await wait(600);
    is('your own element', [tip()?.id, own.getAttribute('aria-describedby')], ['tip', 'tip']); over(document.body, own); await wait(250); is('goes too', !!tip(), false);
  };

  parts.HoverCard = async (page, is) => {
    const a = page.querySelector('[data-card]'), card = page.querySelector('.hcard');
    is('it starts closed', seen(card), false);
    over(a); await wait(600); is('it opens under its link', [seen(card), box(card).top >= box(a).bottom], [true, true]);
    over(card, a); await wait(300); is('it stays under the pointer', seen(card), true);
    over(document.body, card); await wait(300); is('and goes', seen(card), false);
    over(a, document.body); await wait(100); over(document.body, a); await wait(600); is('passing by opens nothing', seen(card), false);
  };

  parts.Toast = async (page, is) => {
    page.textContent = '';
    const all = () => [...document.querySelectorAll('.toasts>.toast')].filter((t) => !t.classList.contains('is-gone')), texts = () => all().map((t) => t.firstChild.textContent || t.textContent);
    const one = vsToast.show('Copied', { ms: 300 }); await wait(150);
    is('it shows', [texts(), all()[0].classList.contains('on'), all()[0].getAttribute('role')], [['Copied'], true, 'status']);
    await wait(500); is('and goes', texts(), []);
    let undone = 0;
    vsToast.show('Moved', { kind: 'ok', action: 'Undo', run: () => { undone++; } }); vsToast.show('No connection', { kind: 'error' }); await wait(150);
    is('they stack', [all().length, all()[1].classList.contains('er'), all()[1].getAttribute('role'), box(all()[0]).bottom < box(all()[1]).top], [2, true, 'alert', true]);
    all()[0].querySelector('.ta').click(); is('the action', [undone, all().length], [1, 1]);
    all()[0].querySelector('[aria-label=Close]').click(); is('an error waits to be closed', all().length, 0);
    for (let i = 1; i < 7; i++) vsToast.show('n' + i); await wait(150); is('at most four', texts(), ['n3', 'n4', 'n5', 'n6']);
    document.querySelector('.toasts').dispatchEvent(new PointerEvent('pointerenter')); await wait(2600); is('they wait under the pointer', all().length, 4);
    document.querySelector('.toasts').dispatchEvent(new PointerEvent('pointerleave')); await wait(2600); is('and go after it', all().length, 0);
    const kept = vsToast.show('Working', { ms: 0 }); await wait(150); kept.close(); is('closed from code', all().length, 0);
    page.innerHTML = '<dialog class="dlg"><div class="dlg-f"><button data-close>x</button></div></dialog>'; vsDialog.open(page.firstChild); vsToast.show('Saved', { action: 'Undo', ms: 0 }); await wait(150);
    is('over a dialog it can be pressed', page.firstChild.contains(all()[0]), true); vsDialog.close(page.firstChild); await wait(150); is('and outlives it', [seen(all()[0]), page.firstChild.contains(all()[0])], [true, false]);
    document.querySelector('.toasts').remove();
  };

  parts.CommandPalette = async (page, is) => {
    const el = page.querySelector('dialog.cp7'), opener = page.querySelector('[aria-haspopup]'), inp = el.querySelector('.cp7-q'), ran = [], on = () => el.querySelector('.cp7-i.on b')?.textContent;
    is('it starts closed', seen(el), false);
    opener.focus(); key(document.body, 'k', { ctrlKey: true }); is('its keys open it', [el.matches(':modal'), at() === inp, on()], [true, true, 'Command']);
    key(document.body, 'k', { ctrlKey: true }); await wait(20); is('and close it', [el.open, at() === opener], [false, true]);
    vsPalette.set(el, [
      { group: 'Actions', title: 'Export selection', hint: 'PNG, SVG', keys: 'Ctrl E', run: () => ran.push('export ' + (at() === opener)) }, { group: 'Actions', title: 'Export as package', scope: 'nfty', run: () => ran.push('package') },
      { group: 'Settings', title: 'Folder', words: 'path directory', run: () => ran.push('folder') }, { group: 'Settings', title: 'Theme', disabled: true }]);
    const type = (t) => { inp.value = t; inp.dispatchEvent(new Event('input', { bubbles: true })); return [...el.querySelectorAll('.cp7-i')].filter(seen).map((r) => r.querySelector('b').textContent); }, groups = () => [...el.querySelectorAll('.cp7-g')].filter(seen).map((g) => g.textContent);
    click(opener); is('it shows them all', [type('').length, groups(), el.querySelector('[role=status]').textContent], [4, ['Actions2', 'Settings2'], '4 results']);
    is('it filters', [type('exp'), groups(), [...el.querySelectorAll('mark')].map((m) => m.textContent)], [['Export selection', 'Export as package'], ['Actions2'], ['Exp', 'Exp']]);
    is('by words that do not show, too', type('direct'), ['Folder']); is('and by its hint', type('svg'), ['Export selection']);
    is('nothing found', [type('zzz'), el.querySelector('.cp7-n').textContent, el.querySelector('[role=status]').textContent], [[], 'Nothing found', 'No results']);
    type(''); key(inp, 'ArrowDown'); is('Down', on(), 'Export as package'); key(inp, 'End'); is('End passes what is not in use', on(), 'Folder'); key(inp, 'ArrowDown'); is('and round', on(), 'Export selection');
    is('it is told', el.querySelector('.cp7-i.on').id === inp.getAttribute('aria-activedescendant'), true);
    is('Run stands where the keys are', [seen(el.querySelector('.cp7-i.on .cp7-run')), seen(el.querySelector('.cp7-i.on .cp7-k>.kbd'))], [true, false]);
    key(inp, 'Enter'); await wait(20); is('Enter closes it and runs it', [ran, el.open], [['export true'], false]);
    click(opener); is('it opens empty again', [inp.value, on()], ['', 'Export selection']); click([...el.querySelectorAll('.cp7-i')][2]); await wait(20); is('a click runs', [ran.pop(), el.open], ['folder', false]);
    inp.insertAdjacentHTML('afterend', '<button class="cp7-scope" type="button" data-scope="nfty" aria-pressed="true">in NFTY</button>'); const chip = el.querySelector('.cp7-scope');
    click(opener); is('a scope', type(''), ['Export as package']); is('Tab turns it off', [key(inp, 'Tab').defaultPrevented, chip.getAttribute('aria-pressed'), [...el.querySelectorAll('.cp7-i')].filter(seen).length], [true, 'false', 4]);
    press(el); await wait(20); is('a press beside it closes it', el.open, false);
    page.insertAdjacentHTML('beforeend', '<span class="iw srch" data-opens="palette"><input aria-label="Find"><kbd class="kbd">/</kbd></span>'); const find = page.querySelector('.srch input');
    key(document.body, '/'); is('a search field opens it by its key', [el.open, at() === inp], [true, true]); vsDialog.close(el); await wait(20);
    find.value = 'fol'; find.dispatchEvent(new Event('input', { bubbles: true })); is('and takes what was typed', [el.open, inp.value, on(), find.value], [true, 'fol', 'Folder', '']); vsDialog.close(el); await wait(20);
  };

  parts.Header = async (page, is) => {
    const html = page.innerHTML, frame = document.createElement('iframe'); page.textContent = ''; page.append(frame);
    frame.style.cssText = 'width:390px;height:700px'; frame.src = '/scripts/filescheck.html';
    await new Promise((r) => { frame.onload = r; });
    const d = frame.contentDocument; d.getElementById('page').innerHTML = html;
    const hdr = d.querySelector('.hdr'), menu = d.querySelector('.menu'), links = [...d.querySelectorAll('.nav a')], open = () => links.filter(seen).length;
    is('on a phone the links are away', [open(), seen(menu), hdr.offsetHeight], [0, true, 64]);
    menu.click(); is('the button shows them all', [open(), menu.getAttribute('aria-expanded'), menu.getAttribute('aria-label')], [links.length, 'true', 'Close menu']);
    is('one below the other, over the page', [new Set(links.map((l) => box(l).top)).size, box(links[0]).top >= 64, box(menu).top < 64], [links.length, true, true]);
    is('high enough for a finger', links.every((l) => box(l).height >= 44), true);
    links[0].focus(); key(links[0], 'Escape'); is('Escape closes it', [open(), d.activeElement === menu, menu.getAttribute('aria-expanded')], [0, true, 'false']);
    menu.click(); links[1].addEventListener('click', (e) => e.preventDefault()); links[1].click(); is('a link closes it', open(), 0);
    menu.click(); d.body.dispatchEvent(new frame.contentWindow.PointerEvent('pointerdown', { bubbles: true })); is('a press on the page closes it', open(), 0);
    menu.click(); frame.style.width = '1100px'; await wait(100); is('with room it is a row again', [hdr.offsetHeight, menu.getAttribute('aria-expanded'), new Set(links.slice(0, 3).map((l) => box(l).top)).size], [64, 'false', 1]);
  };
})(window.partsCheck);
