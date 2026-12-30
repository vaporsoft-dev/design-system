/* Vaporsoft design system · behaviour layer
 * One script that makes the static markup of the components respond. It finds
 * them by their classes, also the ones added to the page later, and needs no
 * setup and no other library. Load it once:
 *   <script src="js/vaporsoft.js" defer></script>
 * docs/USING.md says how parts open and how values are read and sent. For code:
 * vsPop, vsDialog, vsToast, vsPalette, vsValue, vsData, vsFiles, vsMotion and
 * those of single components, each described above its part of this file.
 */
(function () {
  if (window.__vaporsoftBehaviour) return;
  window.__vaporsoftBehaviour = true;
  var doc = document;
  var X = '<svg class="i" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true"><path d="M6 6L18 18M18 6L6 18"/></svg>';
  var CHECK = '<svg class="i" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true"><path d="M5 12L10 17L19 7"/></svg>';

  function closest(t, sel) { return t && t.closest ? t.closest(sel) : null; }
  function disabled(el) { return !el || el.disabled || el.getAttribute('aria-disabled') === 'true' || closest(el, '.dis,[aria-disabled=true],[inert]'); }
  function siblings(el, sel) { return el.parentElement ? Array.prototype.filter.call(el.parentElement.children, function (c) { return c.matches(sel); }) : []; }
  function pressOne(el, sel) {
    siblings(el, sel).forEach(function (b) { b.setAttribute('aria-pressed', b === el ? 'true' : 'false'); b.classList.toggle('on', b === el); });
  }
  function selectOne(el, sel) {
    siblings(el, sel).forEach(function (b) { var on = b === el; b.setAttribute('aria-selected', on ? 'true' : 'false'); b.classList.toggle('on', on); if (on) b.removeAttribute('tabindex'); });
  }
  function flash(el, cls, label, ms) {
    var keep = el.innerHTML, had = el.classList.contains(cls);
    el.classList.add(cls);
    if (label) { var svg = el.querySelector('svg'); el.innerHTML = (svg ? (cls === 'done' ? CHECK : svg.outerHTML) : '') + label; } // copied shows the check
    clearTimeout(el.__t);
    el.__t = setTimeout(function () { el.innerHTML = keep; if (!had) el.classList.remove(cls); }, ms || 1600);
  }


  // ---- Theme switch -------------------------------------------------------
  // [data-theme-switch] on a group of buttons with value="light", "dark" or
  // "system", or on one button that cycles through them. It sets data-theme
  // on the nearest element that has one (normally <html>), remembers the
  // page's choice, and follows the device while System is picked.
  var THEMES = ['light', 'dark', 'system'];
  var prefersDark = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;
  function themeRoot(el) { return (el.parentElement && el.parentElement.closest('[data-theme]')) || doc.documentElement; }
  function syncThemeSwitches(root, choice) {
    root.querySelectorAll('[data-theme-switch]').forEach(function (sw) {
      if (themeRoot(sw) !== root) return;
      if (sw.matches('button')) { sw.setAttribute('aria-label', 'Theme: ' + choice + '. Switch theme'); return; }
      sw.querySelectorAll('button[value]').forEach(function (b) { var on = b.value === choice; b.setAttribute('aria-pressed', on); b.classList.toggle('on', on); });
    });
  }
  function applyTheme(root, choice) {
    root.setAttribute('data-theme-choice', choice);
    root.setAttribute('data-theme', choice === 'system' ? (prefersDark && prefersDark.matches ? 'dark' : 'light') : choice);
    syncThemeSwitches(root, choice);
    if (root === doc.documentElement) { try { localStorage.setItem('vs-theme', choice); } catch (e) { /* private mode */ } }
  }
  if (prefersDark && prefersDark.addEventListener) prefersDark.addEventListener('change', function () {
    doc.querySelectorAll('[data-theme-choice=system]').forEach(function (r) { applyTheme(r, 'system'); });
  });
  function initTheme() {
    var root = doc.documentElement, sw = Array.prototype.find.call(doc.querySelectorAll('[data-theme-switch]'), function (s) { return themeRoot(s) === root; });
    if (!sw) return;
    var saved; try { saved = localStorage.getItem('vs-theme'); } catch (e) { /* private mode */ }
    var pressed = sw.querySelector('button[value][aria-pressed=true]');
    if (THEMES.indexOf(saved) >= 0) applyTheme(root, saved);
    else if (pressed) applyTheme(root, pressed.value);
    else syncThemeSwitches(root, root.getAttribute('data-theme') || 'light');
  }
  if (doc.readyState === 'loading') doc.addEventListener('DOMContentLoaded', initTheme); else initTheme();

  // ---- Select ---------------------------------------------------------------
  // A .sel button with aria-haspopup="listbox" opens the listbox right after it.
  function selList(b) { var n = b && b.nextElementSibling; return n && n.matches('[role=listbox]') ? n : null; }
  function selOptions(lb) { return Array.prototype.slice.call(lb.querySelectorAll('[role=option]:not([aria-disabled=true])')); }
  function selOpen(b, open, focusOption) {
    var lb = selList(b); if (!lb) return;
    b.setAttribute('aria-expanded', open); lb.hidden = !open;
    if (!open) return;
    selOptions(lb).forEach(function (o) { if (!o.hasAttribute('tabindex')) o.tabIndex = -1; });
    if (focusOption) { var o = lb.querySelector('[role=option][aria-selected=true]') || selOptions(lb)[0]; if (o) o.focus(); }
  }
  // Shows an option as the chosen one.
  function selMark(o) {
    var lb = closest(o, '[role=listbox]'), v = lb.previousElementSibling.querySelector('span');
    lb.querySelectorAll('[role=option]').forEach(function (x) { var on = x === o; x.setAttribute('aria-selected', on); x.classList.toggle('on', on); x.classList.toggle('hi', on); });
    if (v) v.textContent = nameOf(o);
  }
  function selPick(o) {
    var b = closest(o, '[role=listbox]').previousElementSibling;
    keep(b); selMark(o); selOpen(b, false); b.focus(); changed(b);
  }
  doc.addEventListener('focusin', function (e) { doc.querySelectorAll('.sel[aria-expanded=true]').forEach(function (b) { var lb = selList(b); if (!b.contains(e.target) && !(lb && lb.contains(e.target))) selOpen(b, false); }); });

  // ---- Code input -------------------------------------------------------------
  // A real input over the boxes (.otp>input) holds the code; the boxes show it.
  function otpPaint(inp) {
    var cells = closest(inp, '.otp').querySelectorAll('span'), v = inp.value, focused = doc.activeElement === inp;
    cells.forEach(function (c, i) { c.textContent = v.charAt(i); c.classList.toggle('on', focused && i === v.length); });
  }

  // ---- Tag input --------------------------------------------------------------
  function addTag(inp, text) {
    var box = inp.parentElement;
    if (!text || Array.prototype.some.call(tagsOf(box), function (c) { return c.firstChild && c.firstChild.textContent.trim().toLowerCase() === text.toLowerCase(); })) return;
    var chip = doc.createElement('span'), b = doc.createElement('button'), svg = box.querySelector('.chip button svg');
    chip.className = 'chip'; chip.append(text);
    b.type = 'button'; b.setAttribute('aria-label', 'Remove ' + text); b.innerHTML = svg ? svg.outerHTML : X;
    chip.append(b); box.insertBefore(chip, inp);
  }

  doc.addEventListener('click', function (e) {
    var t = e.target, el;

    // Close any open select that this click is outside of.
    doc.querySelectorAll('.sel[aria-expanded=true]').forEach(function (b) { var lb = selList(b); if (!b.contains(t) && !(lb && lb.contains(t))) selOpen(b, false); });
    // Theme switch.
    if ((el = closest(t, '[data-theme-switch]'))) {
      var root = themeRoot(el), choice;
      if (el.matches('button')) choice = THEMES[(THEMES.indexOf(root.getAttribute('data-theme-choice') || root.getAttribute('data-theme') || 'light') + 1) % 3];
      else { var tb = closest(t, 'button[value]'); if (!tb || !el.contains(tb)) return; choice = tb.value; }
      if (THEMES.indexOf(choice) >= 0) themeFx(el, t, function () { applyTheme(root, choice); });
      return;
    }
    // Select: open and close, pick an option.
    if ((el = closest(t, '.sel[aria-haspopup]'))) { selOpen(el, el.getAttribute('aria-expanded') !== 'true', e.detail === 0); return; }
    if ((el = closest(t, '[role=option]')) && closest(el, '.sel[aria-haspopup]+[role=listbox]')) { if (!disabled(el)) selPick(el); return; }
    // Tag input: a click on the field's empty space goes to its input.
    if ((el = closest(t, '.iw.tags')) && t === el) { var ti = el.querySelector('input'); if (ti) ti.focus(); return; }

    // Window chrome: menus in the bar, caption keys (see the Window chrome kit block).
    if (vwMenus(t)) return;
    if ((el = closest(t, '.vc-b[data-act]'))) { vwCaption(el); return; }
    if ((el = closest(t, '.vw.is-closed'))) { el.classList.remove('is-closed', 'is-min'); return; }
    if ((el = closest(t, '.vw'))) {
      // Clicking a window focuses it among its peers.
      var peers = el.parentElement ? el.parentElement.querySelectorAll(':scope > .vw') : [];
      if (peers.length > 1) peers.forEach(function (w) { w.classList.toggle('un', w !== el); });
    }
    if ((el = closest(t, '.vc-tab'))) { selectOne(el, '.vc-tab'); return; }

    // Segmented and toggle groups: one pressed at a time.
    if ((el = closest(t, '.seg>button,.seg2>button,.tgl>button,.amt>button,.bk-tg>.btn,[role=group]>button[aria-pressed]'))) {
      if (!disabled(el)) change(el.parentElement, function () { pressOne(el, 'button,.btn'); });
      return;
    }
    // Plain tags toggle when they are links.
    if ((el = closest(t, 'a.tag'))) { el.classList.toggle('on'); return; }
    // The side panel key of a window. The key itself is a toggle button, below.
    if ((el = closest(t, '[data-vw-panel]')) && closest(el, '.vw')) closest(el, '.vw').classList.toggle('no-side', el.getAttribute('aria-pressed') === 'true');
    // Stand-alone toggle buttons.
    if ((el = closest(t, '.btn[aria-pressed],button[aria-pressed]'))) {
      if (!disabled(el)) { var on = el.getAttribute('aria-pressed') !== 'true'; el.setAttribute('aria-pressed', on); el.classList.toggle('on', on); }
      return;
    }
    // Tabs.
    if ((el = closest(t, '[role=tab],.tabs>button,.cw-tabs>button,.cs-tab,.dc-tab'))) {
      if (disabled(el)) return;
      var tabbed = el.getAttribute('aria-selected') !== 'true'; selectOne(el, '[role=tab],button,.cs-tab,.dc-tab');
      if (el.parentElement.matches('.tabs')) { tabShow(el.parentElement); if (tabbed) changed(el.parentElement); }
      return;
    }
    // Options in lists, comboboxes and the command palette.
    if ((el = closest(t, '[role=option],.opt,.cb7-i,.cp7-i'))) {
      if (disabled(el) || el.matches('.gal > .gal-t,.tlist > *') || closest(el, '.cb7,dialog.cp7')) return; // these have their own selection
      var list = closest(el, '[role=listbox],.lb,.cb7,.cp7,.dd') || el.parentElement;
      list.querySelectorAll('[role=option],.opt,.cb7-i,.cp7-i').forEach(function (o) {
        var on = o === el; o.classList.toggle('on', on); o.classList.toggle('hi', on);
        if (o.hasAttribute('aria-selected') || on) o.setAttribute('aria-selected', on ? 'true' : 'false');
      });
      return;
    }
    // Filter chips with a box inside.
    if ((el = closest(t, '.chip.fc7,.chip[aria-pressed]'))) {
      var c = !el.classList.contains('on'); el.classList.toggle('on', c);
      var bx = el.querySelector('.cbx'); if (bx) { bx.classList.toggle('on', c); if (c && !bx.querySelector('svg')) bx.innerHTML = CHECK; }
      if (el.hasAttribute('aria-pressed')) el.setAttribute('aria-pressed', c);
      return;
    }
    // Remove a chip or tag.
    if ((el = closest(t, '.chip button,.tag button,.bdg button,[aria-label^="Remove"]'))) {
      var chip = closest(el, '.chip,.tag,.bdg,.lchip'), back = chip && closest(chip, '.iw.tags'); back = back && back.querySelector('input');
      if (chip) { var tagBox = back && back.parentElement; if (tagBox) keep(tagBox); chip.__gone = true; chip.style.transition = 'opacity .14s'; chip.style.opacity = '0'; setTimeout(function () { chip.remove(); if (back) back.focus(); }, 140); if (tagBox) changed(tagBox); }
      return;
    }
    // Dismiss banners, notices and toasts.
    if ((el = closest(t, '[aria-label=Dismiss],[aria-label=Close].nt-x'))) {
      var box = closest(el, '.bnr,.ntc,.toast,.nt,.ntf,.callout'); if (box && moLeave(box)) return; if (box) { box.style.transition = 'opacity .16s'; box.style.opacity = '0'; setTimeout(function () { box.hidden = true; }, 160); }
      return;
    }
    // Asset card selection boxes.
    if ((el = closest(t, '.as7-ck'))) {
      var sel = !el.classList.contains('on'); el.classList.toggle('on', sel); el.setAttribute('aria-checked', sel);
      if (sel && !el.querySelector('svg')) el.innerHTML = CHECK; return;
    }
    // Checkboxes, radios and switches drawn as spans.
    if ((el = closest(t, '.ch,.cbx,.rdo,.swi,[role=switch],[role=checkbox],[role=radio]'))) {
      if (disabled(el)) return;
      var ctl = el.matches('.cbx,.rdo,.swi,[role=switch],[role=checkbox],[role=radio]') ? el : el.querySelector('.cbx,.rdo,.swi');
      if (!ctl) return;
      if (ctl.matches('.rdo,[role=radio]')) { var grp = radioGroup(ctl); change(closest(grp, '[role=radiogroup]') || ctl, function () { radioPick(ctl, grp); }); }
      else change(ctl, function () { checkSet(ctl, !ctl.classList.contains('on') || ctl.classList.contains('mid')); });
      return;
    }
    // Accordion.
    if ((el = closest(t, '.acc-s'))) { var it = el.parentElement; it.classList.toggle('op'); el.setAttribute('aria-expanded', it.classList.contains('op')); return; }
    // Copy buttons.
    // A .cw-btn copies only when it says Copy; Pause, Clear and the like are the page's own.
    if ((el = closest(t, '.copy,.cw-btn,.dc-copy,.mk-copy')) && (!el.classList.contains('cw-btn') || /copy/i.test(el.getAttribute('aria-label') || el.textContent))) {
      if (el.classList.contains('done') || el.classList.contains('fail')) return;
      var txt = '', code = closest(el, '.cw,.dc-code,.cmd,.ex,.rw');
      if (code) {
        var pre = code.querySelector('pre,code');
        // The prompt ($) is never copied.
        if (pre) { pre = pre.cloneNode(true); if (code.classList.contains('cmd')) pre.querySelectorAll('.p').forEach(function (n) { n.remove(); }); txt = pre.textContent.trim(); }
      }
      if (navigator.clipboard && txt) navigator.clipboard.writeText(txt).catch(function () {});
      flash(el, 'done', 'Copied', 1600); return;
    }
    // Pager steps.
    if ((el = closest(t, '.pgr2-i,.pgr2-s i'))) { var ps = siblings(el, el.tagName.toLowerCase() === 'i' ? 'i' : '.pgr2-i'); ps.forEach(function (p) { p.classList.toggle('on', p === el); }); if (el.tagName.toLowerCase() === 'i') pagerCount(el); return; }
    if ((el = closest(t, '.pgr2-a'))) {
      var pg = closest(el, '.pgr2-h'), steps = pg.querySelectorAll('.pgr2-s i'), cur = Array.prototype.findIndex.call(steps, function (s) { return s.classList.contains('on'); });
      cur = Math.max(0, Math.min(steps.length - 1, cur + (el.getAttribute('aria-label') === 'Previous' ? -1 : 1)));
      steps.forEach(function (s, i) { s.classList.toggle('on', i === cur); }); pagerCount(steps[cur]); return;
    }
  });

  function pagerCount(el) {
    var pg = closest(el, '.pgr2-h'); if (!pg) return;
    var items = pg.querySelectorAll('.pgr2-s i'), n = 0;
    items.forEach(function (s, i) { if (s.classList.contains('on')) n = i + 1; });
    var c = pg.querySelector('.pgr2-n'); if (c) c.innerHTML = '<b>' + String(n).padStart(2, '0') + '</b> / ' + String(items.length).padStart(2, '0');
  }

  // Select keys: arrows open the list and move through it, Home and End
  // jump, a letter jumps to the next option that starts with it, Escape and
  // Tab close. Enter and Space pick (through the click they make).
  doc.addEventListener('keydown', function (e) {
    var t = e.target, b, lb, opts, i, n;
    if (!t.matches) return;
    if (t.matches('.sel[aria-haspopup]') && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) { selOpen(t, true, true); e.preventDefault(); return; }
    if (!t.matches('[role=option]') || !(lb = closest(t, '[role=listbox]')) || !(b = lb.previousElementSibling) || !b.matches('.sel[aria-haspopup]')) return;
    opts = selOptions(lb); i = opts.indexOf(t);
    if (e.key === 'Escape') { selOpen(b, false); b.focus(); e.preventDefault(); return; }
    if (e.key === 'Tab') { selOpen(b, false); return; }
    if (e.key === 'ArrowDown') n = opts[Math.min(opts.length - 1, i + 1)];
    else if (e.key === 'ArrowUp') n = opts[Math.max(0, i - 1)];
    else if (e.key === 'Home') n = opts[0];
    else if (e.key === 'End') n = opts[opts.length - 1];
    else if (e.key.length === 1 && /\S/.test(e.key)) {
      var k = e.key.toLowerCase(), order = opts.slice(i + 1).concat(opts.slice(0, i + 1));
      n = order.find(function (o) { return o.textContent.trim().toLowerCase().indexOf(k) === 0; });
    }
    if (n) { n.focus(); e.preventDefault(); }
  });

  // Tag input: Enter or a comma adds what was typed; Backspace in an empty
  // field removes the last tag.
  doc.addEventListener('keydown', function (e) {
    var inp = e.target;
    if (!inp.matches || !inp.matches('.iw.tags input')) return;
    if ((e.key === 'Enter' || e.key === ',') && inp.value.trim()) { e.preventDefault(); change(inp.parentElement, function () { addTag(inp, inp.value.replace(/,/g, '').trim()); }); inp.value = ''; }
    else if (e.key === 'Backspace' && !inp.value) { var chips = tagsOf(inp.parentElement); if (chips.length) change(inp.parentElement, function () { chips[chips.length - 1].remove(); }); }
  });

  // Code input: keep what the code allows, show it in the boxes, and keep
  // the caret at the end so typing always fills the next box.
  doc.addEventListener('input', function (e) {
    var inp = e.target;
    if (!inp.matches || !inp.matches('.otp>input')) return;
    var max = closest(inp, '.otp').querySelectorAll('span').length;
    inp.value = inp.value.replace(inp.inputMode === 'numeric' ? /\D/g : /\s/g, '').slice(0, max);
    otpPaint(inp);
  });
  ['focusin', 'focusout', 'pointerup'].forEach(function (type) {
    doc.addEventListener(type, function (e) {
      var inp = e.target;
      if (!inp.matches || !inp.matches('.otp>input')) return;
      if (type !== 'focusout') { var end = inp.value.length; inp.setSelectionRange(end, end); }
      setTimeout(function () { otpPaint(inp); });
    });
  });

  // Space and Enter press controls drawn as spans (checkboxes, radios,
  // switches, accordion heads and other role=button elements), as they
  // would a real button.
  doc.addEventListener('keydown', function (e) {
    if (e.key !== ' ' && e.key !== 'Enter') return;
    var el = e.target;
    if (el.matches && el.matches('.gal > .gal-t')) return; // The gallery owns Space and Enter.
    if (e.defaultPrevented || !el.matches || el.matches('button,a,input,textarea,select,[contenteditable]')) return;
    if (!el.matches('[role=checkbox],[role=radio],[role=switch],[role=button],[role=tab],[role=option],.acc-s')) return;
    e.preventDefault(); el.click();
  });

  // Arrow keys move through tabs and segmented groups. Up and down stay with the page where tabs lie side by side.
  doc.addEventListener('keydown', function (e) {
    var el = closest(e.target, '[role=tab],.tabs>button,.seg>button,.tgl>button,.seg2>button,.amt>button'), d = { ArrowLeft: -1, ArrowUp: -1, ArrowRight: 1, ArrowDown: 1, Home: 0, End: 0 }[e.key]; if (!el || d === undefined || e.ctrlKey || e.metaKey || e.altKey) return;
    var tabs = el.parentElement.matches('.tabs'), all = siblings(el, 'button').filter(function (b) { return !disabled(b); }), i = all.indexOf(el);
    if (tabs && /Up|Down/.test(e.key) && !el.parentElement.classList.contains('v') || !d && !tabs) return;
    var n = e.key === 'Home' ? all[0] : e.key === 'End' ? all[all.length - 1] : all[(i + d + all.length) % all.length];
    n.focus(); n.click(); e.preventDefault();
  });

  // Sliders, the compare slider and scroll rails: drag.
  function pct(el, x) { var r = el.getBoundingClientRect(); return Math.max(0, Math.min(100, (x - r.left) / r.width * 100)); }
  // Where a thumb sits, in percent, whether set inline or through --v.
  function thumbAt(s, t) { var r = t.getBoundingClientRect(); return pct(s, r.left + r.width / 2); }
  // A drawn slider with two thumbs. One with a thumb is in Slider below, a range with values in RangeSlider.
  function setSlider(s, p, thumb) {
    var ths = s.querySelectorAll('.th'), fl = s.querySelector('.fl'), ticks = s.querySelectorAll('.tc');
    p = Math.max(0, Math.min(100, p));
    if (ticks.length > 1) { var stepw = 100 / (ticks.length - 1); p = Math.round(p / stepw) * stepw; }
    var ps = Array.prototype.map.call(ths, function (t) { return t === thumb ? p : thumbAt(s, t); });
    thumb.style.left = p + '%';
    ps.sort(function (a, b) { return a - b; });
    if (fl) { fl.style.left = ps[0] + '%'; fl.style.width = (ps[ps.length - 1] - ps[0]) + '%'; }
  }
  doc.addEventListener('pointerdown', function (e) {
    var s = closest(e.target, '.sld:not(.rng)'), c = closest(e.target, '.cmpr'), rail = closest(e.target, '.scr2 .rail'), one = s && s.querySelectorAll('.th').length === 1, was = one && slideOf(s), grip = c && c.querySelector('.h'), had = grip && grip.getAttribute('aria-valuenow');
    if (!s && !c && !rail || s && disabled(s)) return;
    e.preventDefault();
    var thumb = null;
    if (s) {
      if (s.hasAttribute('tabindex')) s.focus(); // the click is kept from focusing it, so arrows still work after a drag
      var p0 = pct(s, e.clientX);
      var near = Array.prototype.reduce.call(s.querySelectorAll('.th'), function (best, t) { var d = Math.abs(thumbAt(s, t) - p0); return !best || d < best.d ? { t: t, d: d } : best; }, null);
      if (!near) return; thumb = near.t;
    }
    function move(ev) {
      if (s && one) slideLive(s, was.min + pct(s, ev.clientX) / 100 * (was.max - was.min)); else if (s) setSlider(s, pct(s, ev.clientX), thumb);
      if (c) splitPut(c, pct(c, ev.clientX));
      if (rail) { var box = closest(rail, '.scr2').querySelector('.c'), r = rail.getBoundingClientRect(); box.scrollTop = (ev.clientY - r.top) / r.height * (box.scrollHeight - box.clientHeight); }
    }
    if (grip) grip.focus({ preventScroll: true });
    move(e);
    if (rail) rail.classList.add('on');
    function up() { doc.removeEventListener('pointermove', move); doc.removeEventListener('pointerup', up); if (rail) rail.classList.remove('on'); if (one && slideOf(s).value !== was.value) changed(s); if (grip && grip.getAttribute('aria-valuenow') !== had) changed(grip); }
    doc.addEventListener('pointermove', move); doc.addEventListener('pointerup', up);
  });
  // Keep custom scroll rails in step with their content.
  doc.addEventListener('scroll', function (e) {
    var c = e.target; if (!c.classList || !c.classList.contains('c') || !closest(c, '.scr2')) return;
    var th = closest(c, '.scr2').querySelector('.rail .th'); if (!th) return;
    var span = c.scrollHeight - c.clientHeight, h = c.clientHeight / c.scrollHeight * 100;
    th.style.height = h + '%'; th.style.top = (span ? c.scrollTop / span * (100 - h) : 0) + '%';
  }, true);
  // ==== Motion (v13, 23 Dec 2026) ==========================================
  // Leave animations for the mo- utilities, button states, number changes,
  // theme transitions and the showcase replay. Pages can call them through
  // window.vsMotion: leave(el), enter(el), state(btn, 'busy'|'done'|'error'|null, ms),
  // number(el, value), replay(el, class).
  var still = window.matchMedia ? window.matchMedia('(prefers-reduced-motion: reduce)') : { matches: false };
  function replay(el, cls) { el.classList.remove(cls); void el.offsetWidth; el.classList.add(cls); }
  // Plays the element's mo- leave, then hides it. Returns false (and does
  // nothing) when the element has no mo- class, so callers can fall back.
  function moLeave(el, then) {
    if (!el || !/(^|\s)mo-(?!out(\s|$))/.test(el.className)) return false;
    if (el.hidden || el.classList.contains('mo-out')) return true;
    var timer;
    function end(ev) {
      if (ev && ev.target !== el) return;
      el.removeEventListener('animationend', end); clearTimeout(timer);
      el.hidden = true; el.classList.remove('mo-out'); if (then) then(el);
    }
    el.addEventListener('animationend', end);
    timer = setTimeout(end, 700); // in case no animation runs
    el.classList.add('mo-out');
    return true;
  }
  function moEnter(el) { el.classList.remove('mo-out'); el.hidden = false; }
  // Busy adds .bz (keep the bz- style class on the button); done and error
  // set .is-done or .is-err. With ms, the state clears itself.
  function moState(el, state, ms) {
    el.classList.remove('is-done', 'is-err');
    el.classList.toggle('bz', state === 'busy');
    if (state === 'busy') el.setAttribute('aria-busy', 'true'); else el.removeAttribute('aria-busy');
    if (state === 'done' || state === 'error') replay(el, state === 'done' ? 'is-done' : 'is-err');
    clearTimeout(el.__moState);
    if (ms && state) el.__moState = setTimeout(function () { moState(el, null); }, ms);
  }
  // A .mk-num counts to the new value; with sv-roll or sv-flash it swaps and marks the change.
  function moNumber(el, value) {
    var to = Number(value), from = parseFloat(el.textContent.replace(/[^\d.-]/g, '')) || 0;
    cancelAnimationFrame(el.__moRaf);
    if (el.classList.contains('sv-roll') || el.classList.contains('sv-flash') || still.matches) {
      el.setAttribute('data-old', el.textContent); el.textContent = String(to); replay(el, 'chg'); return;
    }
    var t0 = performance.now();
    (function step(now) {
      var k = Math.min(1, (now - t0) / 600); k = 1 - Math.pow(1 - k, 3);
      el.textContent = String(Math.round(from + (to - from) * k));
      if (k < 1) el.__moRaf = requestAnimationFrame(step);
    })(t0);
  }
  // Theme switch: its sv-fade, sv-sweep or sv-open class picks the change-over.
  function themeFx(sw, t, apply) {
    var fx = ['fade', 'sweep', 'open'].filter(function (n) { return sw.classList.contains('sv-' + n); })[0];
    if (!fx || still.matches || !doc.startViewTransition) { apply(); return; }
    var h = doc.documentElement, r = (closest(t, 'button') || sw).getBoundingClientRect();
    h.setAttribute('data-theme-fx', fx);
    h.style.setProperty('--tx', Math.round(r.left + r.width / 2) + 'px'); h.style.setProperty('--ty', Math.round(r.top + r.height / 2) + 'px');
    function done() { h.removeAttribute('data-theme-fx'); h.style.removeProperty('--tx'); h.style.removeProperty('--ty'); }
    doc.startViewTransition(apply).finished.then(done, done);
  }
  // [data-mo-close] on a button closes the nearest element with a mo- class.
  doc.addEventListener('click', function (e) {
    var el = closest(e.target, '[data-mo-close]'); if (!el || disabled(el)) return;
    for (var box = el; box && box !== doc.body; box = box.parentElement) if (moLeave(box)) return;
  });
  // Showcase replay, for cards and docs: [data-mo-loop] repeats a change every 2.8 s.
  //   "leave"         leaves, then enters again
  //   "swap"          the shown child leaves while the next one enters
  //   "count:a,b,c"   a .mk-num changes through the values
  //   any other word  that class comes off for a moment and goes back on (is-done, done, chg)
  var loopN = 0;
  setInterval(function () {
    if (still.matches || doc.hidden) return;
    loopN++;
    doc.querySelectorAll('[data-mo-loop]').forEach(function (el) {
      var v = el.getAttribute('data-mo-loop');
      if (v === 'leave') moLeave(el, function () { setTimeout(function () { moEnter(el); }, 400); });
      else if (v === 'swap') {
        var kids = el.children, cur = -1;
        for (var i = 0; i < kids.length; i++) if (!kids[i].hidden) cur = i;
        moEnter(kids[(cur + 1) % kids.length]);
        if (cur >= 0 && !moLeave(kids[cur])) kids[cur].hidden = true;
      } else if (v.indexOf('count:') === 0) {
        var vals = v.slice(6).split(','); moNumber(el.matches('.mk-num') ? el : el.querySelector('.mk-num'), vals[loopN % vals.length]);
      } else { el.classList.remove(v); setTimeout(function () { el.classList.add(v); }, 600); }
    });
  }, 2800);
  window.vsMotion = { leave: moLeave, enter: moEnter, state: moState, number: moNumber, replay: replay };

  // ---- Window chrome kit (components/WindowChrome) ------------------------
  // Caption keys send a cancelable "vs:window" event from their .vw frame,
  // detail { action, frame, button }, action one of minimise, maximise,
  // restore, close, pin, fullscreen, collapse, "snap" (with detail.zone, the
  // x, y, width and height in shares of the screen) and "resize" (with
  // detail.edge) from the resize edges. A host (Electron, Tauri, WebView2) listens and calls
  // preventDefault() to act on its real window; otherwise the in-page window
  // changes itself. The host reports the real state back with a
  // "vs:window-state" event on the frame, detail { maximised, fullscreen,
  // focused, minimised }, which sets the classes and the keys' labels.
  // A frame with data-vw-drag moves by its title bar (pointer, or arrow keys on
  // a focusable title bar); data-vw-resize lets its edges resize it in the page.
  // Double-clicking a title bar maximises or restores a window that has a key for it.
  var VW_ACT = { min: 'minimise', close: 'close', pin: 'pin', fold: 'collapse' };
  var VW_LIVE = 'button,a,input,select,textarea,label,[role=tab],[role=menuitem],[tabindex]:not(.vc),.vc-nodrag';
  var vwFsWin = null;
  function vwSend(win, action, extra) {
    var detail = { action: action, frame: win };
    for (var k in extra) detail[k] = extra[k];
    var ev = new CustomEvent('vs:window', { bubbles: true, cancelable: true, detail: detail });
    return win.dispatchEvent(ev);
  }
  function vwState(win, s) {
    if ('maximised' in s) win.classList.toggle('is-max', !!s.maximised);
    if ('fullscreen' in s) win.classList.toggle('is-full', !!s.fullscreen);
    if ('minimised' in s) win.classList.toggle('is-min', !!s.minimised);
    if ('focused' in s) win.classList.toggle('un', !s.focused);
    var max = win.querySelector('.vc-b[data-act=max]'), full = win.querySelector('.vc-b[data-act=full]'), fold = win.querySelector('.vc-b[data-act=fold]');
    if (max) max.setAttribute('aria-label', win.classList.contains('is-max') ? 'Restore' : 'Maximise');
    if (full) full.setAttribute('aria-label', win.classList.contains('is-full') ? 'Exit full screen' : 'Full screen');
    if (fold) { var open = !win.classList.contains('is-min'); fold.setAttribute('aria-label', open ? 'Collapse' : 'Expand'); fold.setAttribute('aria-expanded', open ? 'true' : 'false'); }
  }
  function vwFull(win, on) {
    var target = win.classList.contains('vw--shell') ? doc.documentElement : win;
    vwFsWin = win;
    if (on && target.requestFullscreen) target.requestFullscreen().catch(function () { vwState(win, { fullscreen: true }); });
    else if (!on && doc.fullscreenElement) doc.exitFullscreen();
    else vwState(win, { fullscreen: on });
  }
  function vwCaption(btn) {
    var win = closest(btn, '.vw'); if (!win || disabled(btn)) return;
    var a = btn.getAttribute('data-act'), max = win.classList.contains('is-max'), full = win.classList.contains('is-full');
    var action = a === 'max' ? (max ? 'restore' : 'maximise') : a === 'full' ? 'fullscreen' : VW_ACT[a];
    if (!action || !vwSend(win, action, { button: btn })) return;
    if (a === 'min' || a === 'fold') vwState(win, { minimised: !win.classList.contains('is-min') });
    else if (a === 'max') vwState(win, { maximised: !max });
    else if (a === 'full') vwFull(win, !full);
    else if (a === 'close') win.classList.add('is-closed');
    else if (a === 'pin') { var on = btn.getAttribute('aria-pressed') !== 'true'; btn.setAttribute('aria-pressed', on ? 'true' : 'false'); btn.classList.toggle('on', on); }
  }
  doc.addEventListener('fullscreenchange', function () {
    if (vwFsWin) vwState(vwFsWin, { fullscreen: !!doc.fullscreenElement });
    if (!doc.fullscreenElement) vwFsWin = null;
  });
  doc.addEventListener('vs:window-state', function (e) { var w = closest(e.target, '.vw'); if (w) vwState(w, e.detail || {}); });
  doc.addEventListener('dblclick', function (e) {
    var bar = closest(e.target, '.vc'); if (!bar || closest(e.target, VW_LIVE)) return;
    var win = closest(bar, '.vw'), key = win && win.querySelector('.vc-b[data-act=max]');
    if (key && !win.classList.contains('is-full')) vwCaption(key);
  });
  // A key with aria-haspopup=menu in a .vc-mw opens the .mnu after it. Escape and a click elsewhere close it.
  var VW_OPEN = '.vc-mw>[aria-haspopup=menu][aria-expanded=true]';
  function vwOpen(key, on, focus) {
    key.setAttribute('aria-expanded', on ? 'true' : 'false');
    var first = on && focus && key.nextElementSibling && key.nextElementSibling.querySelector('[role=menuitem]');
    if (first) first.focus();
  }
  function vwMenus(t) {
    var key = closest(t, '.vc-mw>[aria-haspopup=menu]'), was = key && key.getAttribute('aria-expanded') === 'true';
    var item = closest(t, '.vc-mw>.mnu [role=menuitem]'), stays = closest(t, '.vc-mw>.mnu') && !item;
    if (!stays) doc.querySelectorAll(VW_OPEN).forEach(function (k) { vwOpen(k, false); });
    if (key && !disabled(key)) { if (closest(key, '.vc-more')) vwMore(closest(key, '.vc-more')); vwOpen(key, !was); return true; }
    if (item && closest(item, '.vc-snap')) vwSnap(item);
    return !!item;
  }
  doc.addEventListener('keydown', function (e) {
    var box = closest(e.target, '.vc-mw'), key = box && box.querySelector(':scope>[aria-haspopup=menu]');
    if (!key || !box.querySelector(':scope>.mnu')) return;
    var open = key.getAttribute('aria-expanded') === 'true', down = e.key === 'ArrowDown', up = e.key === 'ArrowUp';
    if (e.key === 'Escape' && open) { vwOpen(key, false); key.focus(); e.preventDefault(); return; }
    if (!down && !up) { if (open && (e.key === 'Enter' || e.key === ' ') && e.target.matches('.mi')) { e.preventDefault(); e.target.click(); } return; }
    e.preventDefault();
    if (!open) { if (key.closest('.vc-more')) vwMore(key.closest('.vc-more')); vwOpen(key, true, true); return; }
    var items = Array.prototype.slice.call(box.querySelectorAll('.mnu [role=menuitem]')), at = items.indexOf(doc.activeElement);
    if (items.length) items[(at + (down ? 1 : at < 0 ? 0 : -1) + items.length) % items.length].focus();
  });
  // A place on the screen. In a page the window goes there inside its parent.
  function vwSnap(btn) {
    var win = closest(btn, '.vw'); if (!win) return;
    var zone = {}; ['x', 'y', 'w', 'h'].forEach(function (k) { zone[k] = +btn.style.getPropertyValue('--' + k) || 0; });
    if (!vwSend(win, 'snap', { zone: zone, button: btn }) || !win.hasAttribute('data-vw-resize') || !win.offsetParent) return;
    var room = win.offsetParent, w = room.clientWidth, h = room.clientHeight;
    vwState(win, { maximised: false, minimised: false });
    win.style.width = Math.round(zone.w * w) + 'px'; win.style.height = Math.round(zone.h * h) + 'px';
    vwMove(win, Math.round(zone.x * w) - win.offsetLeft, Math.round(zone.y * h) - win.offsetTop);
  }
  function vwXY(win) { var m = (win.style.translate || '').match(/-?[\d.]+/g) || []; return [+m[0] || 0, +m[1] || 0]; }
  function vwMove(win, x, y) { win.style.translate = Math.round(x) + 'px ' + Math.round(y) + 'px'; }
  doc.addEventListener('pointerdown', function (e) {
    if (e.button !== 0) return;
    var edge = closest(e.target, '.vw [data-edge]'), bar = !edge && closest(e.target, '.vw[data-vw-drag] .vc');
    if (!edge && (!bar || closest(e.target, VW_LIVE))) return;
    var win = closest(edge || bar, '.vw');
    if (win.classList.contains('is-max') || win.classList.contains('is-full')) return;
    var side = edge && edge.getAttribute('data-edge');
    if (edge && (!vwSend(win, 'resize', { edge: side }) || !win.hasAttribute('data-vw-resize'))) return;
    e.preventDefault();
    var x0 = e.clientX, y0 = e.clientY, p0 = vwXY(win), w0 = win.offsetWidth, h0 = win.offsetHeight;
    var cs = getComputedStyle(win), minW = parseFloat(cs.minWidth) || 0, minH = parseFloat(cs.minHeight) || 0;
    win.classList.add('is-dragging');
    function move(ev) {
      var dx = ev.clientX - x0, dy = ev.clientY - y0, x = p0[0], y = p0[1];
      if (!side) { vwMove(win, x + dx, y + dy); return; }
      if (/e/.test(side)) win.style.width = Math.max(minW, w0 + dx) + 'px';
      if (/s/.test(side)) win.style.height = Math.max(minH, h0 + dy) + 'px';
      if (/w/.test(side)) { var w = Math.max(minW, w0 - dx); win.style.width = w + 'px'; x += w0 - w; }
      if (/n/.test(side)) { var h = Math.max(minH, h0 - dy); win.style.height = h + 'px'; y += h0 - h; }
      vwMove(win, x, y);
    }
    function up() { win.classList.remove('is-dragging'); doc.removeEventListener('pointermove', move); doc.removeEventListener('pointerup', up); }
    doc.addEventListener('pointermove', move); doc.addEventListener('pointerup', up);
  });
  doc.addEventListener('keydown', function (e) {
    var bar = e.target.classList && e.target.classList.contains('vc') && closest(e.target, '.vw[data-vw-drag]');
    var d = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] }[e.key];
    if (!bar || !d || bar.classList.contains('is-max') || bar.classList.contains('is-full')) return;
    e.preventDefault();
    var p = vwXY(bar), step = e.shiftKey ? 32 : 8;
    vwMove(bar, p[0] + d[0] * step, p[1] + d[1] * step);
  });

  // ---- Files (components/FileDrop, components/FilePicker) ------------------
  // The families of the file icons, by extension; anything else is plain.
  var FAMILY = {
    code: 'asm bat c cpp cs css dart docker ex fs go graphql h hs html java js jsx kt lua make nix php ps1 py r rb rs scala sh sql svelte swift tf ts vb vue wasm zig htm',
    bin: 'apk appimg bin deb dll dmg exe flatpak iso msi msix pkg rpm snap sys appimage dylib so',
    data: 'cfg csv db env ini ipynb json jsonl lock parquet proto reg toml tsv xml yaml yml',
    doc: 'docx eml epub ics license log md odt pdf pptx rtf srt tex txt vcf xlsx doc xls ppt',
    img: 'ai blend exr fig gif heic ico jpg png psd raw svg tiff webp jpeg tif',
    med: 'flac glb mid mov mp3 mp4 obj stl ttf wav woff m4a ogg avi mkv webm otf woff2',
    arc: '7z crate gem gz jar nupkg rar tgz vsix whl zip tar xz bz2',
    sys: 'bak cache dmp lnk pdb tmp',
    sec: 'crt gpg kdbx key pem pfx sig'
  };
  var UNITS = ['B', 'KB', 'MB', 'GB', 'TB'];
  function icon(d) { return '<svg class="i" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true"><path d="' + d + '"/></svg>'; }
  function make(tag, cls, text) { var n = doc.createElement(tag); if (cls) n.className = cls; if (text != null) n.textContent = text; return n; }
  function extOf(name) { var m = /[^.]\.([^.]+)$/.exec(name); return m ? m[1].toLowerCase() : ''; }
  function fileSize(bytes) {
    if (bytes == null || isNaN(bytes)) return '';
    var u = 0; while (bytes >= 1024 && u < 4) { bytes /= 1024; u++; }
    return (u && bytes < 10 ? Math.round(bytes * 10) / 10 : Math.round(bytes)) + ' ' + UNITS[u];
  }
  // A page in the colour of its family: with the extension at 48, a band at 16.
  function fileIcon(name, small) {
    var ext = extOf(name), fam = Object.keys(FAMILY).filter(function (f) { return FAMILY[f].split(' ').indexOf(ext) >= 0; })[0], ink = fam ? 'var(--fx-' + fam + ')' : 'var(--mute)';
    if (small) return '<svg class="fi9" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M3.5 1.5h7l3 3v10h-10z" fill="var(--fx-pg)" stroke="var(--fx-ln)"/><path d="M10.5 1.5l3 3h-3z" fill="' + ink + '"/><rect x="5" y="9" width="6" height="3" fill="' + ink + '"/></svg>';
    var span = make('span', 'ft2');
    span.innerHTML = '<svg class="fi9" width="48" height="48" viewBox="0 0 64 64" aria-hidden="true"><path d="M12.5 4.5h28l12 12v44h-40z" fill="var(--fx-pg)" stroke="var(--fx-ln)"/><path d="M40.5 4.5l12 12h-12z" fill="' + ink + '"/><text x="32.5" y="44" text-anchor="middle" font-family="JetBrains Mono,monospace" font-weight="600" font-size="12" fill="' + ink + '"></text></svg>';
    span.querySelector('text').textContent = ext.slice(0, 5).toUpperCase();
    return span;
  }
  // "Images: .png .jpg; Documents: .pdf" as [{ name, exts }]. A list without a name is named after its types.
  function fileTypes(accept) {
    return (accept || '').split(';').map(function (part) {
      var at = part.indexOf(':'), exts = part.slice(at + 1).toLowerCase().split(/[\s,]+/).filter(Boolean).map(function (x) { return x.replace(/^\*?\.?/, ''); });
      return { name: at > 0 ? part.slice(0, at).trim() : exts.join(', ').toUpperCase(), exts: exts };
    }).filter(function (t) { return t.exts.length; });
  }

  // ---- FileDrop ---------------------------------------------------------------
  // A .drop around an <input type="file"> takes files that are dropped on it or
  // picked. The input's accept and multiple decide what it takes, data-max is the
  // largest file in MB. Each file gets a row below, and the files are in the
  // input, so a plain form sends them. To send them at once, listen on the .drop:
  //   drop.addEventListener('vs:files', function (e) {
  //     e.preventDefault();                       // the page takes them from here
  //     e.detail.files.forEach(function (f) {     // f.file, f.signal (aborted by Cancel)
  //       upload(f.file, f.signal, f.progress)    // f.progress(0 to 1)
  //         .then(function () { f.done(); }, function (err) { f.fail(err.message); }); // Retry sends it again
  //     });
  //   });
  function dropInput(d) { return d.querySelector('input[type=file]'); }
  function dropClosed(d) { var inp = dropInput(d); return disabled(d) || !inp || inp.disabled; }
  function dropAllows(inp, file) {
    var accept = inp.accept.toLowerCase().split(',').map(function (a) { return a.trim(); }).filter(Boolean), type = file.type.toLowerCase();
    return !accept.length || accept.some(function (a) { return a.charAt(0) === '.' ? file.name.toLowerCase().slice(-a.length) === a : a.slice(-2) === '/*' ? type.indexOf(a.slice(0, -1)) === 0 : type === a; });
  }
  // The input holds the files of all rows that did not fail.
  function dropSync(d) {
    var bag = new DataTransfer();
    d.__files.forEach(function (f) { if (!f.failed) bag.items.add(f.file); });
    dropInput(d).files = bag.files;
  }
  function dropRow(d, file) {
    var row = make('div', 'upr'), text = make('span'), note = make('small'), bar = make('div', 'pg'), fill = make('i'), end = make('button', 'ib2'), ctrl = new AbortController();
    var item = { file: file, row: row, signal: ctrl.signal, failed: false, progress: progress, done: done, fail: fail, send: send, remove: remove };
    row.setAttribute('role', 'listitem');
    text.append(make('b', '', file.name), note); text.firstChild.title = file.name; bar.append(fill);
    note.setAttribute('aria-live', 'polite');
    end.type = 'button'; row.append(fileIcon(file.name), text, end); row.__item = item;
    function state(cls, label, html, act) { row.classList.remove('ok', 'e'); if (cls) row.classList.add(cls); end.className = act === 'retry' ? 'btn sm' : 'ib2'; end.innerHTML = html; end.setAttribute('aria-label', label + ' ' + file.name); end.setAttribute('data-act', act); }
    function progress(share) {
      share = Math.max(0, Math.min(1, share));
      if (!bar.parentNode) { text.append(bar); state('', 'Cancel', X, 'remove'); note.removeAttribute('aria-live'); }
      note.textContent = fileSize(file.size * share) + ' of ' + fileSize(file.size); fill.style.width = share * 100 + '%';
    }
    function rest(cls, line) { bar.remove(); note.setAttribute('aria-live', 'polite'); note.textContent = line; state(cls, 'Remove', X, 'remove'); }
    function done(line) { rest('ok', line || 'Done \u00b7 ' + fileSize(file.size)); }
    function fail(reason, final) { item.failed = true; rest('e', reason || 'It did not arrive'); if (!final) state('e', 'Retry', 'Retry', 'retry'); if (d.__files.indexOf(item) >= 0) dropSync(d); }
    function send() {
      item.failed = false; if (ctrl.signal.aborted) return;
      rest('', fileSize(file.size)); dropSync(d); dropSend(d, [item]);
    }
    function remove() { ctrl.abort(); d.__files.splice(d.__files.indexOf(item), 1); dropSync(d); row.remove(); (d.nextElementSibling.querySelector('button') || dropInput(d)).focus(); }
    rest('', fileSize(file.size));
    return item;
  }
  function dropSend(d, items) { d.dispatchEvent(new CustomEvent('vs:files', { bubbles: true, cancelable: true, detail: { files: items } })); }
  function dropTake(d, files) {
    var inp = dropInput(d), max = parseFloat(d.getAttribute('data-max')), list = d.nextElementSibling;
    files = Array.prototype.slice.call(files, 0, inp.multiple ? undefined : 1);
    if (!files.length) return;
    if (!list || !list.classList.contains('upl')) { list = make('div', 'upl'); list.setAttribute('role', 'list'); list.setAttribute('aria-label', 'Files'); d.after(list); }
    d.__files = d.__files || [];
    if (!inp.multiple) { d.__files.splice(0).forEach(function (f) { f.row.remove(); }); }
    var items = files.map(function (file) {
      var item = dropRow(d, file); d.__files.push(item); list.append(item.row);
      if (!dropAllows(inp, file)) item.fail('That file type is not allowed', true);
      else if (max && file.size > max * 1048576) item.fail('Larger than ' + max + ' MB', true);
      return item;
    }).filter(function (f) { return !f.failed; });
    dropSync(d);
    if (items.length) dropSend(d, items);
  }
  function dropOver(d, e) {
    var on = !!e, line = d.querySelector('.drop-o'), n = on && e.dataTransfer.items ? e.dataTransfer.items.length : 0;
    if (on && !line) { line = make('span', 'drop-o'); d.insertBefore(line, d.querySelector('span')); }
    if (on) line.textContent = n > 1 && dropInput(d).multiple ? 'Release to add ' + n + ' files' : 'Release to add the file';
    d.classList.toggle('ov', on);
  }
  function hasFiles(e) { return !!e.dataTransfer && Array.prototype.indexOf.call(e.dataTransfer.types, 'Files') >= 0; }
  // A file that misses the well would replace the page, so the page refuses it.
  ['dragenter', 'dragover'].forEach(function (type) {
    doc.addEventListener(type, function (e) {
      if (e.defaultPrevented || !hasFiles(e) || !doc.querySelector('.drop input[type=file]')) return;
      var d = closest(e.target, '.drop'), open = d && !dropClosed(d);
      e.preventDefault(); e.dataTransfer.dropEffect = open ? 'copy' : 'none';
      if (open && type === 'dragenter') dropOver(d, e);
    });
  });
  doc.addEventListener('dragleave', function (e) { var d = closest(e.target, '.drop.ov'); if (d && !d.contains(e.relatedTarget)) dropOver(d); });
  doc.addEventListener('drop', function (e) {
    if (e.defaultPrevented || !hasFiles(e) || !doc.querySelector('.drop input[type=file]')) return;
    e.preventDefault();
    var d = closest(e.target, '.drop'); if (!d || dropClosed(d)) return;
    dropOver(d); dropTake(d, e.dataTransfer.files);
  });
  doc.addEventListener('change', function (e) {
    var d = e.target.type === 'file' && closest(e.target, '.drop'); if (d) dropTake(d, e.target.files);
  });
  doc.addEventListener('reset', function (e) {
    e.target.querySelectorAll('.drop').forEach(function (d) { (d.__files || []).splice(0).forEach(function (f) { f.row.remove(); }); });
  });
  doc.addEventListener('click', function (e) {
    var b = closest(e.target, '.upr button[data-act]'), row = b && b.parentElement, d = closest(e.target, '.drop');
    if (row && row.__item) { row.__item[b.getAttribute('data-act') === 'retry' ? 'send' : 'remove'](); return; }
    // The whole well opens the browser's file dialog, not only the word in it.
    if (d && !dropClosed(d) && !closest(e.target, 'label,input,a,button')) dropInput(d).click();
  });

  // ---- FilePicker ---------------------------------------------------------------
  // A dialog over files the page knows: a library, a project, a server, or the
  // disk in a desktop app. The page says what is in a folder, the picker does the rest:
  //   vsFiles.open(dialog, {
  //     read: function (path, signal) { return fetch('/files?in=' + encodeURIComponent(path), { signal: signal }).then(function (r) { return r.json(); }); },
  //     path: '/Pictures', multiple: true, accept: 'Images: .png .svg; Documents: .pdf',
  //   }).then(function (files) { … });              // [] when the person cancels
  // read gives [{ name, folder, size, modified }], or a promise of it. mode is
  // 'open', 'folder' or 'save'; name is the name to save as; root is what the top
  // folder is called; places is [{ name, path }] for the side.
  var DIR = icon('M2.5 5H8.83L10.94 7H21.5V19H2.5Z');
  var MODES = { open: ['Open', 'Open file'], folder: ['Choose', 'Choose a folder'], save: ['Save', 'Save as'] };
  function rowsOf(dlg) { return Array.prototype.slice.call(dlg.querySelectorAll('.fpk-r')); }
  function picked(dlg) { return rowsOf(dlg).filter(function (r) { return r.getAttribute('aria-selected') === 'true'; }); }
  function join(path, name) { return path.replace(/\/$/, '') + '/' + name; }
  function pickMany(dlg) { return dlg.querySelector('.fpk-o').getAttribute('aria-multiselectable') === 'true'; }
  function pickIs(row, on) { row.setAttribute('aria-selected', on ? 'true' : 'false'); }
  function pickName(row) { return row.querySelector('b').textContent; }
  // Selects rows as a file manager does: plain, with Ctrl one more, with Shift up to here.
  function pickRow(dlg, row, e) {
    var rows = rowsOf(dlg), many = pickMany(dlg), from = rows.indexOf(dlg.__from);
    if (row.getAttribute('aria-disabled') === 'true') return;
    if (many && e.shiftKey && from >= 0) { var a = Math.min(from, rows.indexOf(row)), b = Math.max(from, rows.indexOf(row)); rows.forEach(function (r, i) { pickIs(r, i >= a && i <= b && r.getAttribute('aria-disabled') !== 'true'); }); }
    else if (many && (e.ctrlKey || e.metaKey)) { pickIs(row, row.getAttribute('aria-selected') !== 'true'); dlg.__from = row; }
    else { rows.forEach(function (r) { pickIs(r, r === row); }); dlg.__from = row; }
    rows.forEach(function (r) { r.tabIndex = r === row ? 0 : -1; });
    row.focus();
    var P = dlg.__pick, files = picked(dlg).filter(function (r) { return P && P.mode === 'folder' ? r.hasAttribute('data-folder') : !r.hasAttribute('data-folder'); }), inp = pickField(dlg);
    if (files.length) inp.value = files.length > 1 ? files.map(function (r) { return '"' + pickName(r) + '"'; }).join(' ') : pickName(files[0]);
    else if (!P || P.mode !== 'save') inp.value = '';
    pickReady(dlg);
  }
  function pickField(dlg) { return dlg.querySelector('.fpk-f>.iw input'); }
  function pickReady(dlg, note) {
    var P = dlg.__pick, ok = dlg.querySelector('.fpk-f .btn.p');
    dlg.querySelector('.fpk-n').textContent = note || '';
    if (P) P.replace = false;
    ok.textContent = P ? MODES[P.mode][0] : ok.textContent;
    ok.disabled = !pickField(dlg).value.trim() && !picked(dlg).length && !(P && P.mode === 'folder');
  }
  function pickSay(dlg, title, text, retry) {
    var m = dlg.querySelector('.fpk-m'); m.textContent = '';
    if (!title) return;
    if (retry === 'loom') { var l = make('span', 'loom-ld'); l.innerHTML = '<i></i><i></i><i></i><i></i><i></i><i></i><i></i><i></i><i></i>'; m.append(l); }
    m.append(make('b', '', title)); if (text) m.append(make('span', '', text));
    if (typeof retry === 'function') { var b = make('button', 'btn sm', 'Try again'); b.type = 'button'; b.addEventListener('click', retry); m.append(b); }
  }
  function pickShow(P) {
    var dlg = P.dlg, body = dlg.querySelector('.fpk-o'), q = P.query.toLowerCase(), type = P.types[P.type], sign = P.down ? -1 : 1, by = P.sort;
    var list = P.entries.filter(function (f) {
      return (P.mode !== 'folder' || f.folder) && (!q || f.name.toLowerCase().indexOf(q) >= 0) && (f.folder || !type || !type.exts.length || type.exts.indexOf(extOf(f.name)) >= 0);
    }).sort(function (a, b) {
      var d = by === 'size' ? (a.size || 0) - (b.size || 0) : by === 'modified' ? new Date(a.modified || 0) - new Date(b.modified || 0) : 0;
      return !!b.folder - !!a.folder || sign * (d || a.name.localeCompare(b.name, undefined, { numeric: true, sensitivity: 'base' }));
    });
    body.textContent = ''; dlg.__from = null;
    body.append.apply(body, list.map(function (f, i) {
      var row = make('div', 'fpk-r'), name = make('span');
      row.setAttribute('role', 'option'); row.setAttribute('aria-selected', 'false'); row.tabIndex = i ? -1 : 0; row.__entry = f;
      if (f.folder) row.setAttribute('data-folder', '');
      name.innerHTML = f.folder ? DIR : fileIcon(f.name, true); name.append(make('b', '', f.name)); name.lastChild.title = f.name;
      row.append(name, make('small', '', f.modified ? new Date(f.modified).toLocaleDateString(undefined, { dateStyle: 'medium' }) : ''), make('small', '', f.folder ? '' : fileSize(f.size)));
      return row;
    }));
    body.scrollTop = 0;
    dlg.querySelectorAll('.fpk-c [data-sort]').forEach(function (b) { var on = b.getAttribute('data-sort') === by; b.setAttribute('aria-pressed', on); b.classList.toggle('down', on && P.down); });
    if (list.length) pickSay(dlg);
    else if (q) pickSay(dlg, 'Nothing found', 'No name here has \u201c' + P.query + '\u201d in it.');
    else if (P.entries.length) pickSay(dlg, P.mode === 'folder' ? 'No folders here' : 'No ' + type.name + ' here', P.mode === 'folder' ? 'Choose takes the folder you are in.' : 'Pick another type to see the other files.');
    else pickSay(dlg, 'This folder is empty');
    pickReady(dlg);
  }
  function pickGo(P, path, back) {
    var dlg = P.dlg, bc = dlg.querySelector('.bc'), at = '', parts = path.split('/').filter(Boolean);
    if (!back && P.path != null && P.path !== path) P.back.push(P.path);
    P.path = path; P.query = ''; dlg.querySelector('.fpk-b input').value = ''; P.entries = [];
    if (P.mode !== 'save') pickField(dlg).value = '';
    bc.textContent = '';
    // The way here, the last three folders of it when it is long.
    [P.root].concat(parts).forEach(function (name, i, all) {
      if (i) at += '/' + name;
      if (i && i < all.length - 3) { if (i === 1) bc.append(make('span', 'sp2', '/'), make('span', '', '\u2026')); return; }
      if (i) bc.append(make('span', 'sp2', '/'));
      var last = i === all.length - 1, n = make(last ? 'span' : 'button', '', name);
      if (last) n.setAttribute('aria-current', 'page'); else { n.type = 'button'; n.setAttribute('data-path', at || '/'); }
      bc.append(n);
    });
    dlg.querySelector('[data-act=back]').disabled = !P.back.length;
    dlg.querySelector('[data-act=up]').disabled = !parts.length;
    dlg.querySelectorAll('.fpk-s [data-path]').forEach(function (b) { var on = b.getAttribute('data-path') === path; b.classList.toggle('on', on); if (on) b.setAttribute('aria-current', 'page'); else b.removeAttribute('aria-current'); });
    if (P.abort) P.abort.abort();
    var ctrl = P.abort = new AbortController(), body = dlg.querySelector('.fpk-o'), had = body.contains(doc.activeElement) || !dlg.contains(doc.activeElement);
    body.textContent = ''; pickSay(dlg); pickReady(dlg);
    var slow = setTimeout(function () { pickSay(dlg, 'Reading the folder', '', 'loom'); }, 400);
    return Promise.resolve().then(function () { return P.read(path, ctrl.signal); }).then(function (list) {
      clearTimeout(slow); if (ctrl.signal.aborted) return;
      P.entries = list || []; pickShow(P);
      // The row that had the keys is gone, so the first new one gets them.
      if (had) (body.querySelector('.fpk-r') || dlg.querySelector('[data-act=up]')).focus();
    }, function (err) {
      clearTimeout(slow); if (ctrl.signal.aborted) return;
      pickSay(dlg, 'This folder does not open', err && err.message, function () { pickGo(P, path, true); });
    });
  }
  function pickClose(dlg, files) {
    var P = dlg.__pick; dlg.__pick = null;
    if (P) { P.abort.abort(); P.resolve(files); }
    if (dlg.open) dlg.close();
  }
  function pickTake(dlg) {
    var P = dlg.__pick; if (!P) return;
    var rows = picked(dlg), name = pickField(dlg).value.trim(), one = rows.length === 1 && rows[0].__entry;
    function full(f) { return Object.assign({}, f, { path: join(P.path, f.name) }); }
    if (one && one.folder && P.mode !== 'folder') { pickGo(P, join(P.path, one.name)); return; }
    var files = rows.map(function (r) { return r.__entry; }).filter(function (f) { return P.mode === 'folder' ? f.folder : !f.folder; });
    var known = P.entries.filter(function (f) { return f.name.toLowerCase() === name.toLowerCase(); })[0];
    if (P.mode === 'folder') { if (!one && known && known.folder) files = [known]; pickClose(dlg, files.length ? files.map(full) : [{ name: P.path.split('/').pop() || P.root, folder: true, path: P.path }]); return; }
    if (P.mode === 'save') {
      var type = P.types[P.type]; if (!name) return;
      if (/[\\/:*?"<>|]/.test(name)) { pickReady(dlg, 'A name can\u2019t have any of these: \\ / : * ? " < > |'); return; }
      if (type && type.exts.length && type.exts.indexOf(extOf(name)) < 0) { name += '.' + type.exts[0]; known = P.entries.filter(function (f) { return f.name.toLowerCase() === name.toLowerCase(); })[0]; }
      if (known && known.folder) { pickGo(P, join(P.path, known.name)); return; }
      if (known && !P.replace) { pickReady(dlg, known.name + ' is already here. Replace it?'); P.replace = true; dlg.querySelector('.fpk-f .btn.p').textContent = 'Replace'; return; }
      pickClose(dlg, [{ name: name, path: join(P.path, name) }]); return;
    }
    if (files.length && (files.length > 1 || files[0].name === name)) { pickClose(dlg, files.map(full)); return; }
    if (!known) { pickReady(dlg, 'There is no \u201c' + name + '\u201d here.'); return; }
    if (known.folder) pickGo(P, join(P.path, known.name)); else pickClose(dlg, [full(known)]);
  }
  function pickOpen(dlg, o) {
    if (dlg.__pick) pickClose(dlg, []);
    var mode = MODES[o.mode] ? o.mode : 'open', types = mode === 'folder' ? [] : fileTypes(o.accept), many = !!o.multiple && mode === 'open';
    if (types.length > 1) types.unshift({ name: 'All of these types', exts: types.reduce(function (all, t) { return all.concat(t.exts); }, []) });
    if (types.length && mode === 'open') types.push({ name: 'All files', exts: [] });
    if (types.length > 1 && mode === 'save') types.shift();
    var P = dlg.__pick = { dlg: dlg, read: o.read, mode: mode, root: o.root || 'Files', types: types, type: 0, back: [], sort: 'name', down: false, query: '', entries: [] };
    dlg.querySelector('.fpk-h h3').textContent = o.title || MODES[mode][1];
    dlg.querySelector('.fpk-o').setAttribute('aria-multiselectable', many);
    pickField(dlg).value = o.name || '';
    var side = dlg.querySelector('.fpk-s'), sel = dlg.querySelector('.fpk-t');
    if (o.places) {
      side.textContent = '';
      side.append.apply(side, o.places.map(function (p) { var b = make('button', 'sb-i'); b.type = 'button'; b.setAttribute('data-path', p.path); b.innerHTML = DIR; b.append(p.name); return b; }));
    }
    sel.hidden = !types.length;
    if (types.length) {
      var box = sel.querySelector('[role=listbox]'); box.textContent = '';
      types.forEach(function (t, i) { var n = make('div', 'opt', t.name); n.setAttribute('role', 'option'); n.setAttribute('aria-selected', !i); box.append(n); });
      sel.querySelector('.sel>span').textContent = types[0].name;
    }
    if (dlg.open) dlg.removeAttribute('open');
    dlg.showModal();
    var done = new Promise(function (resolve) { P.resolve = resolve; });
    pickGo(P, o.path || '/').then(function () { if (mode === 'save') { var f = pickField(dlg), dot = f.value.lastIndexOf('.'); f.focus(); f.setSelectionRange(0, dot > 0 ? dot : f.value.length); } else { var r = dlg.querySelector('.fpk-r'); if (r) r.focus(); } });
    return done;
  }
  doc.addEventListener('click', function (e) {
    var dlg = closest(e.target, '.fpk'), P = dlg && dlg.__pick, el; if (!dlg) return;
    if ((el = closest(e.target, '.fpk-r'))) { pickRow(dlg, el, e); return; }
    if (closest(e.target, '.fpk-h .ib2,.fpk-f .btn:not(.p)')) { pickClose(dlg, []); return; }
    if (!P) return;
    if (closest(e.target, '.fpk-f .btn.p')) pickTake(dlg);
    else if (closest(e.target, '[data-act=back]')) pickGo(P, P.back.pop(), true);
    else if (closest(e.target, '[data-act=up]')) pickGo(P, P.path.replace(/\/[^/]*$/, '') || '/');
    else if ((el = closest(e.target, '[data-path]'))) pickGo(P, el.getAttribute('data-path'));
    else if ((el = closest(e.target, '[data-sort]'))) { var by = el.getAttribute('data-sort'); P.down = P.sort === by ? !P.down : by !== 'name'; P.sort = by; pickShow(P); }
  });
  doc.addEventListener('dblclick', function (e) { var r = closest(e.target, '.fpk-r'), dlg = closest(r, '.fpk'); if (r) pickEnter(dlg, r); });
  // Opens a folder, or takes the selected files.
  function pickEnter(dlg, row) {
    var P = dlg.__pick; if (!P) return;
    if (row.__entry.folder && picked(dlg).length < 2) pickGo(P, join(P.path, row.__entry.name)); else pickTake(dlg);
  }
  doc.addEventListener('change', function (e) {
    var P = closest(e.target, '.fpk-t') && closest(e.target, '.fpk').__pick; if (!P) return;
    P.type = Array.prototype.findIndex.call(P.dlg.querySelectorAll('.fpk-t [role=option]'), function (o) { return o.getAttribute('aria-selected') === 'true'; }); pickShow(P);
  });
  doc.addEventListener('input', function (e) {
    var dlg = closest(e.target, '.fpk'), P = dlg && dlg.__pick; if (!P) return;
    if (e.target === pickField(dlg)) { rowsOf(dlg).forEach(function (r) { pickIs(r, false); }); pickReady(dlg); }
    else { P.query = e.target.value.trim(); pickShow(P); }
  });
  // Esc closes a modal dialog by itself; its close event answers the page. The event comes late,
  // so a dialog that is open again by then belongs to the next question.
  doc.addEventListener('close', function (e) { if (e.target.matches && e.target.matches('.fpk') && !e.target.open && e.target.__pick) pickClose(e.target, []); }, true);
  doc.addEventListener('keydown', function (e) {
    var dlg = closest(e.target, '.fpk'), row = closest(e.target, '.fpk-r'), P = dlg && dlg.__pick, rows, i, n; if (!dlg) return;
    if (e.key === 'Enter' && e.target === pickField(dlg)) { e.preventDefault(); if (e.target.value.trim()) pickTake(dlg); return; }
    if (P && e.altKey && e.key === 'ArrowUp' || row && e.key === 'Backspace') { var up = dlg.querySelector('[data-act=' + (e.key === 'Backspace' && P && P.back.length ? 'back' : 'up') + ']'); if (!up.disabled) up.click(); e.preventDefault(); return; }
    if (!row || e.altKey) return;
    rows = rowsOf(dlg); i = rows.indexOf(row);
    if (e.key === 'Enter') { e.preventDefault(); pickEnter(dlg, row); return; }
    if (e.key === ' ') { e.preventDefault(); pickRow(dlg, row, { ctrlKey: true }); return; }
    if ((e.ctrlKey || e.metaKey) && e.key === 'a' && pickMany(dlg)) { e.preventDefault(); dlg.__from = rows[0]; pickRow(dlg, rows[rows.length - 1], { shiftKey: true }); return; }
    if (e.key === 'ArrowDown') n = rows[i + 1]; else if (e.key === 'ArrowUp') n = rows[i - 1];
    else if (e.key === 'Home') n = rows[0]; else if (e.key === 'End') n = rows[rows.length - 1];
    else if (e.key.length === 1 && !e.ctrlKey && !e.metaKey) n = rows.slice(i + 1).concat(rows.slice(0, i)).filter(function (r) { return pickName(r).toLowerCase().indexOf(e.key.toLowerCase()) === 0; })[0];
    if (n) { e.preventDefault(); pickRow(dlg, n, { shiftKey: e.shiftKey && /Arrow|Home|End/.test(e.key) }); }
  });
  window.vsFiles = { open: pickOpen, size: fileSize };

  // ---- SearchField --------------------------------------------------------------
  // .iw.srch: what is typed swaps the shortcut hint for a clear button, Esc clears, and the
  // keys in the hint (/ or Ctrl K) go to the field from anywhere on the page.
  function searchShow(box) {
    var inp = box.querySelector('input'), hint = box.querySelectorAll('.kbd,.kc'), x = box.querySelector('.xb'), full = !!inp.value;
    if (full && !x) { x = make('button', 'xb'); x.type = 'button'; x.setAttribute('aria-label', 'Clear'); x.innerHTML = X; box.append(x); }
    if (x) x.hidden = !full;
    hint.forEach(function (k) { k.hidden = full; });
  }
  function searchClear(box) {
    var inp = box.querySelector('input'); inp.value = ''; inp.focus();
    inp.dispatchEvent(new Event('input', { bubbles: true }));
  }
  // The keys of a hint: { key: 'k', ctrl: true }.
  function searchKeys(box) {
    var names = Array.prototype.map.call(box.querySelectorAll('.kbd'), function (k) { return k.textContent.trim().toLowerCase(); }), key = names.pop();
    return key && { key: key, ctrl: names.indexOf('ctrl') >= 0, meta: names.indexOf('\u2318') >= 0, alt: names.indexOf('alt') >= 0 };
  }
  doc.addEventListener('input', function (e) { var box = closest(e.target, '.srch'); if (box) searchShow(box); });
  doc.addEventListener('click', function (e) { var x = closest(e.target, '.srch .xb'); if (x) searchClear(closest(x, '.srch')); });
  doc.addEventListener('keydown', function (e) {
    var box = closest(e.target, '.srch');
    if (box && e.key === 'Escape' && box.querySelector('input').value) { e.preventDefault(); e.stopPropagation(); searchClear(box); return; }
    if (e.defaultPrevented || !e.key) return;
    var typing = closest(e.target, 'input,textarea,select,[contenteditable]');
    Array.prototype.some.call(doc.querySelectorAll('.srch'), function (s) {
      var k = searchKeys(s), inp = s.querySelector('input');
      if (!k || k.key !== e.key.toLowerCase() || k.ctrl !== e.ctrlKey || k.meta !== e.metaKey || k.alt !== e.altKey) return false;
      if (typing && !k.ctrl && !k.meta && !k.alt || inp.disabled || !inp.getClientRects().length || closest(s, '[inert]')) return false;
      e.preventDefault(); if (palDoor(s)) palOpen(palDoor(s)); else { inp.focus(); inp.select(); } return true;
    });
  });

  // ---- Dialog -------------------------------------------------------------------
  // vsDialog.open(dialog, { outside: true }).then(function (answer) { … }): the browser
  // stacks the dialogs, keeps the focus in and gives it back. The answer is the value of
  // the button that was pressed, or '' when the person leaves.
  var dialogs = [];
  function dialogTop() { dialogs.forEach(function (d, i) { d.classList.toggle('under', i < dialogs.length - 1); }); }
  function dialogOpen(dlg, o) {
    if (dialogs.indexOf(dlg) >= 0) return Promise.reject(new Error('This dialog is already open.'));
    dlg.removeAttribute('open'); dlg.returnValue = ''; dlg.__outside = !!(o && o.outside);
    dlg.showModal(); dialogs.push(dlg); dialogTop();
    // A form starts in its first field, a question on its safest button.
    var first = ['[autofocus]', ':is(.dlg-b,.pa-b) :is(input,textarea,select):not(:disabled,[type=hidden])', '.dlg-f [data-close]', '.dlg-f button'].reduce(function (found, s) { return found || dlg.querySelector(s); }, null);
    if (first) first.focus();
    return new Promise(function (resolve) {
      dlg.addEventListener('close', function () { dialogs.splice(dialogs.indexOf(dlg), 1); dialogTop(); if (toasts && dlg.contains(toasts)) toastHost(); resolve(dlg.returnValue); }, { once: true });
    });
  }
  // As Esc does: the page can call preventDefault on the cancel event to keep it open.
  function dialogLeave(dlg) { if (dlg.dispatchEvent(new Event('cancel', { cancelable: true }))) dlg.close(''); }
  doc.addEventListener('click', function (e) {
    var b = closest(e.target, 'dialog button'), dlg = b && closest(b, 'dialog'); if (!dlg || dialogs.indexOf(dlg) < 0 || closest(b, '.is-float,.toasts')) return;
    if (b.hasAttribute('data-close') || b.matches('.drw .pa-h [aria-label=Close]')) dialogLeave(dlg);
    else if (b.value && closest(b, '.dlg-f,.pa-f')) dlg.close(b.value);
  });
  // The press, not the click, which also lands here when a selection in the dialog ends outside.
  doc.addEventListener('pointerdown', function (e) { var dlg = e.target.matches && e.target.matches('dialog.drw>.bk') ? e.target.parentElement : e.target; if (dlg.__outside && dialogs.indexOf(dlg) >= 0) dialogLeave(dlg); });
  window.vsDialog = { open: dialogOpen, close: function (dlg, answer) { dlg.close(answer == null ? '' : String(answer)); } };

  // ---- Toolbar ------------------------------------------------------------------
  // Left, Right, Home and End go from button to button. Fields and sliders keep these keys.
  doc.addEventListener('keydown', function (e) {
    var bar = closest(e.target, '.tbar'), step = { ArrowLeft: -1, ArrowRight: 1, Home: -1e9, End: 1e9 }[e.key];
    if (!bar || !step || e.defaultPrevented || e.ctrlKey || e.metaKey || e.altKey || e.shiftKey || !closest(e.target, 'button,a')) return;
    var all = Array.prototype.filter.call(bar.querySelectorAll('button,a[href],input,select'), function (b) { return !b.disabled && b.getClientRects().length; });
    var to = all[Math.max(0, Math.min(all.length - 1, all.indexOf(closest(e.target, 'button,a')) + step))];
    e.preventDefault(); to.focus();
  });

  // Runs start once for every element with the class, also for those added later.
  var starts = [];
  function each(name, start) { eachOf(doc.getElementsByClassName(name), name, start); }
  function eachOf(all, name, start) {
    var mark = '__' + name;
    starts.push(function () { for (var i = 0; i < all.length; i++) if (!all[i][mark]) { all[i][mark] = true; start(all[i]); } });
    starts[starts.length - 1]();
  }
  new MutationObserver(function () { starts.forEach(function (s) { s(); }); }).observe(doc.documentElement, { childList: true, subtree: true });
  function changed(el) { el.dispatchEvent(new Event('change', { bubbles: true })); }
  function tell(el, name, detail) { el.dispatchEvent(new CustomEvent(name, { bubbles: true, detail: detail })); }

  // ---- Item navigator: index and count, independent of the item content -----------
  function itemNavNumber(value, fallback) {
    var n = Number(value);
    return value !== null && Number.isSafeInteger(n) ? n : fallback;
  }
  function itemNavRead(el) {
    var count = Math.max(0, itemNavNumber(el.getAttribute('data-item-count'), 0));
    var index = count ? Math.max(0, Math.min(count - 1, itemNavNumber(el.getAttribute('data-selected-index'), 0))) : -1;
    return { count: count, index: index };
  }
  function itemNavRender(el) {
    var state = itemNavRead(el), prev = el.querySelector('[data-item-step="-1"]'), next = el.querySelector('[data-item-step="1"]'), pos = el.querySelector('.item-nav-position');
    var mark = el.querySelector('.item-nav-boundary');
    if (mark && (mark.dataset.index !== String(state.index) || mark.dataset.count !== String(state.count))) mark.remove();
    if (el.getAttribute('data-selected-index') !== String(state.index)) el.setAttribute('data-selected-index', state.index);
    var canPrev = state.index > 0, canNext = state.index + 1 < state.count;
    if ((doc.activeElement === prev && !canPrev) || (doc.activeElement === next && !canNext)) el.focus();
    if (prev) prev.disabled = !canPrev;
    if (next) next.disabled = !canNext;
    var label = (state.index + 1) + ' of ' + state.count;
    if (pos) {
      var current = pos.querySelector('.item-nav-current'), total = pos.querySelector('.item-nav-total');
      var currentText = String(state.index + 1), totalText = ' of ' + state.count;
      pos.style.setProperty('--item-nav-digits', String(state.count).length);
      if (current && total) {
        if (current.textContent !== currentText) current.textContent = currentText;
        if (total.textContent !== totalText) total.textContent = totalText;
      } else if (pos.textContent !== label) pos.textContent = label;
    }
    return state;
  }
  function itemNavMove(el, index) {
    var before = itemNavRead(el), to = before.count ? Math.max(0, Math.min(before.count - 1, index)) : -1;
    if (to === before.index) return;
    el.setAttribute('data-selected-index', to);
    var state = itemNavRender(el);
    if (state.count > 1 && (to === 0 || to === state.count - 1) && el.animate &&
        !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      var mark = doc.createElement('span');
      mark.className = 'item-nav-boundary';
      mark.setAttribute('aria-hidden', 'true');
      mark.dataset.index = to;
      mark.dataset.count = state.count;
      var arrow = el.querySelector(to === 0 ? '[data-item-step="-1"]' : '[data-item-step="1"]');
      if (arrow) {
        arrow.appendChild(mark);
        // Animate only the paint, not the button's compositing layer or its label.
        var color = 'color-mix(in srgb, currentColor 36%, transparent)';
        var fade = mark.animate([{backgroundColor:'transparent', easing:'ease-in-out'},{backgroundColor:color, offset:100/480, easing:'ease-in-out'},{backgroundColor:'transparent'}], {duration:480});
        fade.finished.then(function () { mark.remove(); }, function () { mark.remove(); });
      }
    }
    tell(el, 'vs:itemnavigate', state);
  }
  each('item-nav', itemNavRender);
  new MutationObserver(function (changes) {
    var touched = new Set();
    changes.forEach(function (m) { if (m.target.classList.contains('item-nav')) touched.add(m.target); });
    touched.forEach(itemNavRender);
  }).observe(doc.documentElement, { subtree: true, attributes: true, attributeFilter: ['data-item-count','data-selected-index'] });
  doc.addEventListener('click', function (e) {
    var arrow = closest(e.target, 'button[data-item-step]'), el = closest(arrow, '.item-nav');
    if (el && !arrow.disabled) itemNavMove(el, itemNavRead(el).index + Number(arrow.getAttribute('data-item-step')));
  });
  doc.addEventListener('keydown', function (e) {
    var el = closest(e.target, '.item-nav');
    if (!el || e.defaultPrevented || e.altKey || e.ctrlKey || e.shiftKey || e.metaKey || !['ArrowLeft','ArrowRight','Home','End'].includes(e.key)) return;
    var state = itemNavRead(el), target = e.key === 'Home' ? 0 : e.key === 'End' ? state.count - 1 : state.index + (e.key === 'ArrowLeft' ? -1 : 1);
    e.preventDefault(); itemNavMove(el, target);
  });

  // ---- Parts that open ------------------------------------------------------------
  // A button with aria-haspopup="menu" or "dialog" opens the part that its aria-controls names, or the one right after it,
  // or after the text field it stands in: a menu (.mnu), a popover (.pop), a calendar (.cal), or a <dialog>. Esc, a press
  // elsewhere and the button itself close it, and the focus goes back. vsPop.open(el, button) and vsPop.close(el) do it from code.
  var floats = []; // what floats over the page, the last one on top
  function floatOf(el) { return floats.filter(function (f) { return f.el === el; })[0]; }
  // Above everything, also where a parent clips it or has a blur. Without popovers it is only fixed.
  function lift(el, on) {
    if (!el.showPopover) return;
    if (on) { el.setAttribute('popover', 'manual'); if (!el.matches(':popover-open')) el.showPopover(); }
    else { if (el.matches(':popover-open')) el.hidePopover(); el.removeAttribute('popover'); }
  }
  // Beside its button, on the side with room, and inside the window.
  function place(f) {
    var el = f.el, st = el.style, z = el.currentCSSZoom || 1, a = f.at.getBoundingClientRect ? f.at.getBoundingClientRect() : f.at;
    var W = doc.documentElement.clientWidth, H = window.innerHeight, below = H - a.bottom - f.gap - 8, above = a.top - f.gap - 8;
    if (f.wide) st.width = a.width / z + 'px';
    st.setProperty('--room', (f.side === 'right' ? H - 16 : Math.max(below, above)) / z + 'px');
    var w = el.offsetWidth * z, h = el.offsetHeight * z, up = false, x = f.mid ? a.left + (a.width - w) / 2 : a.left, y;
    if (f.side === 'right') { x = a.right + w + 8 > W && a.left - w >= 8 ? a.left - w : a.right; y = a.top - 5; }
    else { up = f.side === 'above' ? above >= h || above > below : below < h && above > below; y = up ? a.top - f.gap - h : a.bottom + f.gap; }
    x = Math.max(8, Math.min(W - w - 8, x)); if (!f.wide) y = Math.max(8, Math.min(H - h - 8, y));
    if (f.wide) x = a.left;
    st.left = (x - f.x) / z + 'px'; st.top = (y - f.y) / z + 'px';
    // Where its pointer goes: the middle of the button, or near the start of a wide one.
    st.setProperty('--at', Math.max(12, Math.min(w - 12, a.left + (f.mid ? a.width / 2 : Math.min(a.width / 2, 29)) - x)) / z + 'px');
    el.classList.toggle('is-up', up);
  }
  // o: at (what it stands beside), key (the button), side, gap, mid, wide (as wide as at), soft (a tip), sub (a menu in a menu), done.
  function floatOpen(el, o) {
    floatClose(el);
    var f = Object.assign({ el: el, gap: 4, back: o.key }, o), st = el.style;
    el.hidden = false; el.classList.add('is-float'); lift(el, true);
    st.animation = 'none'; st.left = st.top = '0';
    var r = el.getBoundingClientRect(); f.x = r.left; f.y = r.top; // not 0 where a parent holds what is fixed
    st.animation = '';
    floats.push(f); place(f);
    if (f.key && !f.soft) f.key.setAttribute('aria-expanded', 'true');
    return f;
  }
  function floatClose(el) {
    var f = floatOf(el); if (!f) return;
    floats.slice().forEach(function (g) { if (g !== f && el.contains(g.el)) floatClose(g.el); });
    floats.splice(floats.indexOf(f), 1);
    if (el.contains(doc.activeElement) && f.back && f.back.isConnected) f.back.focus({ preventScroll: true });
    lift(el, false); el.hidden = true; el.classList.remove('is-float', 'is-up');
    ['left', 'top', 'width', '--room', '--at'].forEach(function (p) { el.style.removeProperty(p); });
    if (f.key && !f.soft) f.key.setAttribute('aria-expanded', 'false');
    if (f.done) f.done();
  }
  // Closes what the element is not a part of.
  function floatLeave(t) {
    floats.slice().reverse().forEach(function (f) { if (!f.soft && !f.sub && !f.el.contains(t) && !(f.key && f.key.contains(t)) && !(f.hold && f.hold.contains(t))) floatClose(f.el); });
  }
  doc.addEventListener('pointerdown', function (e) { floatLeave(e.target); });
  doc.addEventListener('focusin', function (e) { floatLeave(e.target); });
  var floatTick = 0;
  function floatMove(e) {
    if (!floats.length || floatTick) return;
    var from = e.target;
    floatTick = requestAnimationFrame(function () {
      floatTick = 0;
      floats.slice().forEach(function (f) {
        if (from !== doc && f.el.contains(from)) return;
        var a = f.at.getBoundingClientRect && f.at.getBoundingClientRect();
        if (!f.el.isConnected || a && (!f.at.isConnected || a.bottom < 0 || a.top > window.innerHeight)) floatClose(f.el); else if (floatOf(f.el)) place(f);
      });
    });
  }
  doc.addEventListener('scroll', floatMove, true); window.addEventListener('resize', floatMove);
  doc.addEventListener('keydown', function (e) {
    var f = e.key === 'Escape' && floats.filter(function (g) { return !g.soft; }).pop(); if (!f) return;
    e.preventDefault(); e.stopPropagation(); floatClose(f.el);
  }, true);

  function opened(key) {
    var id = key.getAttribute('aria-controls'), el = id ? doc.getElementById(id) : key.nextElementSibling || closest(key, '.iw') && closest(key, '.iw').nextElementSibling;
    return el && el.matches('.mnu,.pop,.cal,dialog,[role=menu],[role=dialog]') ? el : null;
  }
  function popOpen(el, key) {
    var typed = el.matches('.cal') && key && calField(key); if (typed && typed.value.trim()) calRead(el, typed);
    var f = floatOpen(el, { at: typed ? closest(key, '.iw') : key, key: key, gap: el.matches('.pop') ? 10 : 4 });
    var first = el.querySelector('[autofocus],.cal-g [tabindex="0"]') || el.querySelector('a[href],button:not(:disabled),input:not(:disabled),select,textarea,[tabindex="0"]');
    if (!first) { if (!el.hasAttribute('tabindex')) el.tabIndex = -1; first = el; }
    first.focus({ preventScroll: true }); return f;
  }
  doc.addEventListener('click', function (e) {
    var shut = closest(e.target, '.is-float [data-close]'); if (shut) { floatClose(closest(shut, '.is-float')); return; }
    var key = closest(e.target, '[aria-haspopup=menu],[aria-haspopup=dialog],[aria-haspopup=true]'), el = key && !closest(key, '.vc-mw') && opened(key);
    if (!el || disabled(key)) return;
    if (floatOf(el)) floatClose(el);
    else if (el.matches('.mnu,[role=menu]')) menuOpen(el, key, e.detail ? null : 0);
    else if (!el.matches('dialog')) popOpen(el, key);
    else if (el.matches('.cp7')) palOpen(el);
    else if (dialogs.indexOf(el) < 0) { key.setAttribute('aria-expanded', 'true'); dialogOpen(el, { outside: !el.matches('.dlg') }).then(function () { key.setAttribute('aria-expanded', 'false'); }); }
  });
  window.vsPop = { open: function (el, key) { if (el.matches('.mnu')) menuOpen(el, key); else popOpen(el, key); }, close: floatClose };

  // ---- Menu -----------------------------------------------------------------------
  // The arrows, Home, End and a letter move, Enter and Space press the line, Right and Left go into a menu in the menu.
  // A line is pressed after the menu has closed, so what it opens gives the focus back to the button. Lines with the
  // role menuitemcheckbox or menuitemradio turn their check and send change.
  // data-menu="id" on an area opens that menu by the other mouse button or the menu key. vs:menu comes first, with the target.
  function menuLines(m) { return Array.prototype.filter.call(m.querySelectorAll('.mi'), function (l) { return closest(l, '.mnu') === m && !disabled(l) && !l.hidden; }); }
  // to: the line to start on, or null for the menu itself.
  function menuOpen(m, key, to, o) {
    var f = floatOpen(m, Object.assign({ at: key, key: key }, o)), lines = menuLines(m);
    if (!m.hasAttribute('tabindex')) m.tabIndex = -1;
    m.querySelectorAll('.mi').forEach(function (l) { if (!l.hasAttribute('tabindex')) l.tabIndex = -1; if (disabled(l)) l.setAttribute('aria-disabled', 'true'); });
    if (to !== false) (to == null ? m : lines[to < 0 ? lines.length - 1 : to] || m).focus({ preventScroll: true });
    return f;
  }
  function menuInner(line) { return line.matches('[aria-haspopup]') ? opened(line) : null; }
  function menuInto(line, to) { return menuOpen(menuInner(line), line, to, { side: 'right', gap: 0, sub: true }); }
  function menuCheck(line) {
    var one = line.getAttribute('role') === 'menuitemradio';
    (one ? siblings(line, '[role=menuitemradio]') : [line]).forEach(function (l) {
      var on = one ? l === line : l.getAttribute('aria-checked') !== 'true', box = l.querySelector('.ckx');
      l.setAttribute('aria-checked', on); if (box) box.innerHTML = on ? CHECK : '';
    });
  }
  doc.addEventListener('click', function (e) {
    var line = closest(e.target, '.mnu.is-float .mi'), root = line; if (!line) return;
    if (disabled(line)) { e.preventDefault(); e.stopPropagation(); return; }
    if (menuInner(line)) return;
    var turns = /^menuitem(checkbox|radio)$/.test(line.getAttribute('role'));
    if (turns) menuCheck(line);
    while ((root = closest(root.parentElement, '.mnu.is-float'))) line.__root = root;
    floatClose(line.__root);
    if (turns) changed(line);
  }, true);
  doc.addEventListener('keydown', function (e) {
    var t = e.target, key = closest(t, '[aria-haspopup=menu]'), m = closest(t, '.mnu.is-float'), lines, i, to, f;
    if (e.ctrlKey || e.metaKey || e.altKey || e.defaultPrevented) return;
    if (!m) {
      if (key && !closest(key, '.vc-mw') && !disabled(key) && (e.key === 'ArrowDown' || e.key === 'ArrowUp') && (m = opened(key))) { e.preventDefault(); menuOpen(m, key, e.key === 'ArrowUp' ? -1 : 0); }
      return;
    }
    lines = menuLines(m); i = lines.indexOf(t); f = floatOf(m);
    if (e.key === 'ArrowDown') to = lines[(i + 1) % lines.length];
    else if (e.key === 'ArrowUp') to = lines[(i < 1 ? lines.length : i) - 1];
    else if (e.key === 'Home') to = lines[0]; else if (e.key === 'End') to = lines[lines.length - 1];
    else if (e.key === 'Tab') { while (f && f.sub) f = floatOf(closest(f.key, '.mnu')); if (f) floatClose(f.el); return; }
    else if (e.key === 'ArrowLeft') { if (f.sub) floatClose(m); }
    else if (e.key === 'ArrowRight' || e.key === 'Enter' || e.key === ' ') { if (i < 0) { e.preventDefault(); return; } if (menuInner(t)) menuInto(t, 0); else if (e.key !== 'ArrowRight') t.click(); }
    else if (e.key.length === 1) to = lines.slice(i + 1).concat(lines.slice(0, i + 1)).filter(function (l) { return l.textContent.trim().toLowerCase().indexOf(e.key.toLowerCase()) === 0; })[0];
    else return;
    e.preventDefault(); if (to) to.focus();
  });
  // The pointer moves the one highlight there is, and rests on a line to open the menu in it.
  var menuRest;
  doc.addEventListener('pointerover', function (e) {
    var line = e.pointerType !== 'touch' && closest(e.target, '.mnu.is-float .mi'), m; if (!line || disabled(line)) return;
    m = closest(line, '.mnu'); if (doc.activeElement !== line) line.focus({ preventScroll: true });
    clearTimeout(menuRest);
    menuRest = setTimeout(function () {
      floats.slice().forEach(function (f) { if (f.sub && f.key !== line && closest(f.key, '.mnu') === m) floatClose(f.el); });
      if (floatOf(m) && menuInner(line) && !floatOf(menuInner(line))) menuInto(line, false);
    }, 160);
  });
  doc.addEventListener('contextmenu', function (e) {
    var area = closest(e.target, '[data-menu]'), m = area && doc.getElementById(area.getAttribute('data-menu')); if (!m || disabled(area) || m.contains(e.target)) return;
    if (!area.dispatchEvent(new CustomEvent('vs:menu', { bubbles: true, cancelable: true, detail: { target: e.target, menu: m } }))) return;
    e.preventDefault();
    var x = e.clientX, y = e.clientY; if (!x && !y) { var r = e.target.getBoundingClientRect(); x = r.left; y = r.bottom; }
    var back = area.contains(doc.activeElement) ? doc.activeElement : null; // the element that had the keys gets them back
    menuOpen(m, null, null, { at: { left: x, right: x, top: y, bottom: y, width: 0, height: 0 }, gap: 0, back: back });
  });

  each('ckx', function (box) { if (!box.firstChild && box.parentElement.getAttribute('aria-checked') === 'true') box.innerHTML = CHECK; });

  // ---- Tooltip and HoverCard ------------------------------------------------------
  // data-tip="Copy" on a control shows a tip, with data-tip-keys="Ctrl C" its shortcut. A .tip of your own is named by
  // aria-describedby, a .hcard by data-card. After 500 ms of the pointer, at once by the keyboard; Esc and a press hide it.
  var tipBox, tipNow = null, tipNext = null, tipIn, tipOut;
  function tipHost(el) { var h = closest(el, 'dialog[open],[data-theme]'); return h && h !== doc.documentElement ? h : doc.body; }
  function tipOwn(key) {
    var id = key.getAttribute('data-card') || (key.getAttribute('aria-describedby') || '').split(' ')[0], el = id && doc.getElementById(id);
    return el && el.matches('.tip,.hcard') ? el : null;
  }
  function tipKey(t) { var k = closest(t, '[data-tip],[data-card],[aria-describedby]'); return k && (k.getAttribute('data-tip') || tipOwn(k)) ? k : null; }
  function hintShow(key) {
    tipHide(); tipNext = null; if (!key.isConnected || key.getAttribute('aria-expanded') === 'true') return;
    var el = tipOwn(key), text = key.getAttribute('data-tip'), keys = key.getAttribute('data-tip-keys'), card = el && el.matches('.hcard');
    if (!el) {
      el = tipBox = tipBox || make('span', 'tip'); el.id = 'vs-tip'; el.setAttribute('role', 'tooltip'); el.textContent = text;
      (keys || '').split(' ').filter(Boolean).forEach(function (k) { el.append(make('kbd', 'kbd', k)); });
      tipHost(key).append(el);
      if (text !== key.getAttribute('aria-label') || keys) { var was = key.getAttribute('aria-describedby'); key.setAttribute('aria-describedby', was ? was + ' vs-tip' : 'vs-tip'); }
    }
    tipNow = { el: el, key: key };
    floatOpen(el, { at: key, key: key, back: null, soft: true, side: card ? 'below' : 'above', mid: !card, gap: 8 });
  }
  function tipHide() {
    clearTimeout(tipIn); clearTimeout(tipOut); tipOut = 0; if (!tipNow) return;
    var n = tipNow, ids; tipNow = null; floatClose(n.el);
    if (n.el !== tipBox) return;
    ids = (n.key.getAttribute('aria-describedby') || '').split(' ').filter(function (i) { return i && i !== 'vs-tip'; }).join(' ');
    if (ids) n.key.setAttribute('aria-describedby', ids); else n.key.removeAttribute('aria-describedby');
    n.el.remove();
  }
  doc.addEventListener('pointerover', function (e) {
    if (e.pointerType === 'touch') return;
    var t = e.target, k = tipKey(t);
    if (tipNow && (tipNow.el.contains(t) || k === tipNow.key)) { clearTimeout(tipOut); tipOut = 0; k = null; }
    else if (tipNow && !tipOut) tipOut = setTimeout(tipHide, 200); // time to reach the card
    if (k === tipNext) return;
    clearTimeout(tipIn); tipNext = k; if (k) tipIn = setTimeout(function () { hintShow(k); }, 500);
  });
  doc.addEventListener('focusin', function (e) { var k = tipKey(e.target); if (k === e.target && k.matches(':focus-visible')) hintShow(k); });
  doc.addEventListener('focusout', function (e) { if (tipNow && tipNow.key === e.target) tipHide(); });
  doc.addEventListener('pointerdown', function (e) { if (!tipNow || !tipNow.el.contains(e.target)) { tipHide(); tipNext = null; } });
  doc.addEventListener('keydown', function (e) { if (e.key === 'Escape') { tipHide(); tipNext = null; } });

  // ---- Toast ----------------------------------------------------------------------
  // vsToast.show('Copied') shows a line for 2 s, 4 s with an action. Options: kind 'ok' or 'error' (stays until it is
  // closed), action and run (a button and what it does), ms (0 stays), look (a style class). It gives back { close }.
  // At most four stand on each other, and all wait while the pointer or the focus is on them.
  var toasts, toastAll = [], ALERT = 'M12 2.5L22.5 20.5H1.5ZM12 9V14M12 17V18';
  function toastHost() {
    if (!toasts || !toasts.isConnected && !toastAll.length) {
      toasts = make('div', 'toasts'); toasts.setAttribute('role', 'region'); toasts.setAttribute('aria-label', 'Messages');
      ['pointerenter', 'focusin'].forEach(function (n) { toasts.addEventListener(n, function () { toastAll.forEach(function (t) { clearTimeout(t.timer); }); }); });
      ['pointerleave', 'focusout'].forEach(function (n) { toasts.addEventListener(n, function () { toastAll.forEach(toastWait); }); });
    }
    // In the dialog on top, because the page below it can't be pressed.
    var host = dialogs[dialogs.length - 1] || tipHost(doc.activeElement);
    if (toasts.parentNode !== host) host.append(toasts);
    lift(toasts, false); lift(toasts, true);
  }
  function toastWait(t) { clearTimeout(t.timer); if (t.ms) t.timer = setTimeout(t.close, t.ms); }
  function toastShow(text, o) {
    o = o || {};
    var bad = o.kind === 'error', el = make('div', 'toast' + (o.kind ? bad ? ' er' : ' ok' : '') + (o.look ? ' ' + o.look : '')), t = { el: el, close: close, ms: o.ms != null ? o.ms : bad ? 0 : o.action ? 4000 : 2000 };
    function close() {
      var i = toastAll.indexOf(t); if (i < 0) return;
      toastAll.splice(i, 1); clearTimeout(t.timer); el.classList.remove('on'); el.classList.add('is-gone');
      setTimeout(function () { el.remove(); if (!toastAll.length && toasts && !toasts.children.length) lift(toasts, false); }, 200);
    }
    function button(cls, label, run) { var b = make('button', cls, label); b.type = 'button'; b.addEventListener('click', function () { close(); if (run) run(); }); el.append(b); return b; }
    toastHost();
    el.setAttribute('role', bad ? 'alert' : 'status');
    if (o.kind) el.innerHTML = bad ? icon(ALERT) : CHECK;
    el.append(make('span', '', text));
    if (o.action) button('ta', o.action, o.run);
    if (bad || t.ms === 0 && !o.quiet) { var x = button('ta tx', ''); x.setAttribute('aria-label', 'Close'); x.innerHTML = X; }
    toastAll.push(t); toasts.append(el); while (toastAll.length > 4) toastAll[0].close();
    void el.offsetWidth; el.classList.add('on'); toastWait(t);
    return { close: close };
  }
  window.vsToast = { show: toastShow };

  // ---- Header ---------------------------------------------------------------------
  // On a phone the links are behind the menu button.
  function navSet(hdr, open, back) {
    var b = hdr.querySelector('.menu'); if (!b) return;
    hdr.classList.toggle('is-open', open); b.setAttribute('aria-expanded', open); b.setAttribute('aria-label', open ? 'Close menu' : 'Menu');
    if (back) b.focus();
  }
  function navOpen() { return doc.querySelector('.hdr.is-open'); }
  each('hdr', function (hdr) { navSet(hdr, hdr.classList.contains('is-open')); });
  doc.addEventListener('click', function (e) {
    var b = closest(e.target, '.hdr .menu'), hdr = closest(e.target, '.hdr'); if (!hdr) return;
    if (b) { var open = !hdr.classList.contains('is-open'); navSet(hdr, open); if (open && !e.detail) { var a = hdr.querySelector('.nav a'); if (a) a.focus(); } }
    else if (closest(e.target, '.hdr.is-open a')) navSet(hdr, false);
  });
  doc.addEventListener('keydown', function (e) { var hdr = e.key === 'Escape' && !e.defaultPrevented && navOpen(); if (hdr) navSet(hdr, false, true); });
  doc.addEventListener('pointerdown', function (e) { var hdr = navOpen(); if (hdr && !hdr.contains(e.target)) navSet(hdr, false); });
  window.addEventListener('resize', function () { var hdr = navOpen(); if (hdr && !hdr.querySelector('.menu').getClientRects().length) navSet(hdr, false); });

  // ---- Values and forms -----------------------------------------------------------
  // vsValue.get(el) and vsValue.set(el, value) read and set every control that is not an <input>, and each sends
  // change when a person changes it. In a <form> it is sent under its data-name, like the name of an input: a checkbox
  // or a switch only when it is on (as data-value, or "on"), a range as two values, tags as one each. Reset takes it back.
  function nameOf(o) {
    if (o.hasAttribute('aria-label')) return o.getAttribute('aria-label');
    var c = o.cloneNode(true); c.querySelectorAll('.mu,.ck,small,svg').forEach(function (n) { n.remove(); }); return c.textContent.trim();
  }
  function valueName(o) { return o.hasAttribute('data-value') ? o.getAttribute('data-value') : o.matches('button[value]') ? o.value : nameOf(o.matches('.rdo') && !o.hasAttribute('aria-label') ? o.parentElement : o); }
  function among(list, v) { return Array.prototype.filter.call(list, function (o) { return valueName(o) === v; })[0]; }
  function tagsOf(box) { return Array.prototype.filter.call(box.querySelectorAll('.chip'), function (c) { return !c.__gone; }); }
  // For each kind: which elements, how to read it, how to set it.
  var KINDS = [
    ['.cal', function (el) { return el.hasAttribute('data-range') ? el.__from ? [el.__from, el.__to || el.__from] : [] : el.__from || ''; }, function (el, v) { calSet(el, v); }],
    ['.tlist', function (el) { var o = el.querySelector('[aria-selected=true]'); return o ? valueName(o) : ''; }, function (el, v) { timePick(el, among(el.children, v)); }],
    ['.rng', function (el) { var r = rangeOf(el); return [r.start, r.end]; }, function (el, v) { rangeSet(el, +v[0], +v[1]); }],
    ['.sld', function (el) { return slideOf(el).value; }, function (el, v) { slideSet(el, +v); }],
    ['.num', function (el) { return stepOf(el).value; }, function (el, v) { stepSet(el, +v); }],
    ['.sel', function (el) { var lb = selList(el), o = lb && lb.querySelector('[aria-selected=true]'); return o ? valueName(o) : ''; }, function (el, v) { var o = among(selList(el).querySelectorAll('[role=option]'), v); if (o) selMark(o); }],
    ['.iw.tags', function (el) { return tagsOf(el).map(function (c) { return c.firstChild.textContent.trim(); }); }, function (el, v) { var inp = el.querySelector('input'); tagsOf(el).forEach(function (c) { c.remove(); }); v.forEach(function (t) { addTag(inp, t); }); }],
    ['[role=radiogroup]', function (el) { var r = el.querySelector('.rdo.on,[role=radio][aria-checked=true]'); return r ? valueName(r) : ''; }, function (el, v) { radioPick(among(el.querySelectorAll('.rdo,[role=radio]'), v), el); }],
    ['.cbx,.swi,[role=checkbox],[role=switch]', function (el) { return el.classList.contains('on') || el.getAttribute('aria-checked') === 'true'; }, function (el, v) { checkSet(el, !!v); }],
    ['.seg,.seg2,.tgl,.amt,[role=group]', function (el) { var b = el.querySelector('[aria-pressed=true]'); return b ? valueName(b) : ''; }, function (el, v) { var b = among(el.querySelectorAll('button'), v); if (b) pressOne(b, 'button'); }]
  ];
  function kindOf(el) { return KINDS.filter(function (k) { return el.matches(k[0]); })[0]; }
  function valueGet(el) { var k = kindOf(el); return k ? k[1](el) : el.value; }
  function valueSet(el, v) { var k = kindOf(el); keep(el); if (k) k[2](el, v); else el.value = v; }
  // What it was before the first change, for the reset of a form.
  function keep(el) { if (el.__was === undefined) el.__was = valueGet(el); }
  // A person changes it: act does so, and change is sent if it is another value then.
  function change(el, act) { keep(el); var was = JSON.stringify(valueGet(el)); act(); if (JSON.stringify(valueGet(el)) !== was) changed(el); }
  doc.addEventListener('formdata', function (e) {
    e.target.querySelectorAll('[data-name]').forEach(function (el) {
      if (disabled(el) || closest(el, 'fieldset:disabled')) return;
      var v = valueGet(el); v = v === true ? el.getAttribute('data-value') || 'on' : v === false ? '' : v;
      [].concat(v).forEach(function (one) { if (one !== '') e.formData.append(el.getAttribute('data-name'), one); });
    });
  });
  doc.addEventListener('reset', function (e) { e.target.querySelectorAll('[data-name]').forEach(function (el) { if (el.__was !== undefined) valueSet(el, el.__was); }); });
  window.vsValue = { get: valueGet, set: valueSet };

  // ---- Checkbox, radio, switch ------------------------------------------------------
  function checkSet(ctl, on) {
    ctl.classList.remove('mid', 'mx'); ctl.classList.toggle('on', on);
    if (ctl.classList.contains('cbx') && on && !ctl.querySelector('svg')) ctl.innerHTML = CHECK;
    if (ctl.hasAttribute('aria-checked')) ctl.setAttribute('aria-checked', on);
    var lbl = ctl.parentElement && ctl.parentElement.querySelector('.st-v,.sw-st'); if (lbl) lbl.textContent = on ? 'On' : 'Off';
  }
  function radioGroup(r) { return closest(r, '.rw,[role=radiogroup],.cl') || r.parentElement.parentElement; }
  function radios(grp) { return Array.prototype.slice.call(grp.querySelectorAll('.rdo,[role=radio]')); }
  // Only the chosen one is in the tab order; the arrows go to the others.
  function radioTabs(grp) { var all = radios(grp).filter(function (r) { return r.hasAttribute('tabindex'); }), on = all.filter(function (r) { return r.classList.contains('on') && !disabled(r); })[0] || all[0]; all.forEach(function (r) { r.tabIndex = r === on ? 0 : -1; }); }
  function radioPick(ctl, grp) {
    radios(grp).forEach(function (r) { r.classList.toggle('on', r === ctl); if (r.hasAttribute('aria-checked')) r.setAttribute('aria-checked', r === ctl); });
    radioTabs(grp);
  }
  each('rdo', function (r) { if (r.hasAttribute('tabindex')) radioTabs(radioGroup(r)); });
  doc.addEventListener('keydown', function (e) {
    var r = e.target, d = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 }[e.key], all, to; if (!d || !r.matches || !r.matches('.rdo,[role=radio]')) return;
    all = radios(radioGroup(r)).filter(function (o) { return !disabled(o); }); to = all[(all.indexOf(r) + d + all.length) % all.length];
    e.preventDefault(); if (to) { to.focus(); to.click(); }
  });

  // ---- Slider -----------------------------------------------------------------------
  // .sld: aria-valuemin, aria-valuemax and aria-valuenow are its limits and its value, data-step its step. input is sent
  // on the way of a drag, change at its end. Page Up and Page Down go ten steps. Ticks (.tc) are the steps when it has some.
  function slideOf(s) {
    var n = function (a, d) { var v = parseFloat(s.getAttribute(a)); return isNaN(v) ? d : v; }, min = n('aria-valuemin', 0), max = n('aria-valuemax', 100), ticks = s.querySelectorAll('.tc').length, th = s.querySelector('.th');
    return { min: min, max: max, step: ticks > 1 ? (max - min) / (ticks - 1) : n('data-step', 1), value: n('aria-valuenow', th ? min + thumbAt(s, th) / 100 * (max - min) : min) };
  }
  function slideSet(s, v) {
    var o = slideOf(s), th = s.querySelector('.th'), fl = s.querySelector('.fl'); if (!th || !isFinite(v)) return;
    v = Math.max(o.min, Math.min(o.max, v)); if (v > o.min && v < o.max) v = Math.min(o.max, +(o.min + Math.round((v - o.min) / o.step) * o.step).toFixed(10));
    var p = o.max > o.min ? (v - o.min) / (o.max - o.min) * 100 : 0;
    s.style.setProperty('--v', p + '%'); th.style.left = p + '%'; if (fl) { fl.style.left = '0'; fl.style.width = p + '%'; }
    s.setAttribute('aria-valuenow', v);
  }
  function slideLive(s, v) { keep(s); var was = slideOf(s).value; slideSet(s, v); if (slideOf(s).value === was) return false; s.dispatchEvent(new Event('input', { bubbles: true })); return true; }
  doc.addEventListener('keydown', function (e) {
    var s = e.target; if (!s.matches || !s.matches('.sld:not(.rng)') || disabled(s) || !s.querySelector('.th')) return;
    var o = slideOf(s), to = { ArrowLeft: o.value - o.step, ArrowDown: o.value - o.step, ArrowRight: o.value + o.step, ArrowUp: o.value + o.step, PageDown: o.value - 10 * o.step, PageUp: o.value + 10 * o.step, Home: o.min, End: o.max }[e.key];
    if (to === undefined) return;
    e.preventDefault(); if (slideLive(s, to)) changed(s);
  });

  // ---- NumberStepper -----------------------------------------------------------------
  // .num: data-min (0 when it has none), data-max and data-step. A button held down repeats.
  function stepOf(el) {
    var n = function (a, d) { var v = parseFloat(el.getAttribute(a)); return isNaN(v) ? d : v; }, t = el.querySelector('output').firstChild;
    return { min: n('data-min', 0), max: n('data-max', Infinity), step: n('data-step', 1), value: parseFloat((t ? t.textContent : '0').replace(/,/g, '')) || 0 };
  }
  function stepSet(el, v) {
    var o = stepOf(el), out = el.querySelector('output'), b = el.querySelectorAll('button');
    v = Math.max(o.min, Math.min(o.max, +v.toFixed(10)));
    if (out.firstChild) out.firstChild.textContent = String(v); else out.textContent = String(v);
    // Not disabled, which would take the focus from the hand that is on it.
    [v <= o.min, v >= o.max].forEach(function (end, i) { var k = b[i ? b.length - 1 : 0]; if (end) k.setAttribute('aria-disabled', 'true'); else k.removeAttribute('aria-disabled'); });
  }
  function stepBy(el, d) { if (el.getAttribute('aria-disabled') !== 'true') change(el, function () { var o = stepOf(el); stepSet(el, o.value + d * o.step); }); }
  each('num', function (el) { if (el.querySelector('output') && el.querySelectorAll('button').length > 1) stepSet(el, stepOf(el).value); });
  doc.addEventListener('keydown', function (e) { var el = closest(e.target, '.num'), d = { ArrowUp: 1, ArrowDown: -1 }[e.key]; if (el && d && el.querySelector('output')) { e.preventDefault(); stepBy(el, d); } });
  // Runs again and again while a button is held. The click that ends it does not count.
  function repeats(sel, run) {
    doc.addEventListener('pointerdown', function (e) {
      var b = e.button ? null : closest(e.target, sel), t; if (!b) return;
      b.__held = false;
      function end() { clearTimeout(t); ['pointerup', 'pointercancel'].forEach(function (n) { doc.removeEventListener(n, end); }); b.removeEventListener('pointerleave', end); }
      (function again(ms) { t = setTimeout(function () { b.__held = true; run(b); again(60); }, ms); })(400);
      ['pointerup', 'pointercancel'].forEach(function (n) { doc.addEventListener(n, end); }); b.addEventListener('pointerleave', end);
    });
    doc.addEventListener('click', function (e) { var b = closest(e.target, sel); if (!b) return; if (b.__held && e.detail) b.__held = false; else run(b); });
  }
  repeats('.num button', function (b) { var el = closest(b, '.num'); if (el.querySelector('output')) stepBy(el, b.getAttribute('aria-label') === 'Less' ? -1 : 1); });

  // ---- DatePicker ----------------------------------------------------------------------
  // .cal: the days of a month. data-value is the day as 2026-12-21, or 2026-12-14/2026-12-18 with data-range; data-min and
  // data-max limit it. A calendar that a button in a text field opens fills that field, and reads what is typed in it.
  var MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
  var WEEK = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
  function dayUTC(iso) { return new Date(iso + 'T00:00:00Z'); }
  function dayISO(y, m, d) { var t = new Date(Date.UTC(2000, m, d)); t.setUTCFullYear(y, m, d); return t.toISOString().slice(0, 10); }
  function dayAdd(iso, n) { var t = dayUTC(iso); return dayISO(t.getUTCFullYear(), t.getUTCMonth(), t.getUTCDate() + n); }
  // The same day of another month, or its last one.
  function monthAdd(iso, n) { var t = dayUTC(iso), y = t.getUTCFullYear(), m = t.getUTCMonth() + n, last = +dayISO(y, m + 1, 0).slice(8); return dayISO(y, m, Math.min(t.getUTCDate(), last)); }
  function today() { var t = new Date(); return dayISO(t.getFullYear(), t.getMonth(), t.getDate()); }
  function weekday(iso) { return (dayUTC(iso).getUTCDay() + 6) % 7; }
  function dayName(iso, full) { var t = dayUTC(iso), m = MONTHS[t.getUTCMonth()]; return t.getUTCDate() + ' ' + (full ? m : m.slice(0, 3)) + ' ' + t.getUTCFullYear(); }
  // "21 Dec 2026", "Dec 21, 2026", "21.12.2026" and "2026-12-21"; with slashes nobody knows which one is the month.
  function dayRead(text) {
    var p = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(text = text.trim()), q = /^(\d{1,2})\.(\d{1,2})\.(\d{4})$/.exec(text), w = /^(\d{1,2})\.?\s+([a-z]{3,})\.?,?\s+(\d{4})$/i.exec(text), v = /^([a-z]{3,})\.?\s+(\d{1,2}),?\s+(\d{4})$/i.exec(text), y, m, d, iso;
    if (p) { y = p[1]; m = p[2] - 1; d = p[3]; } else if (q) { y = q[3]; m = q[2] - 1; d = q[1]; }
    else if (w || v) { y = (w || v)[3]; d = w ? w[1] : v[2]; m = MONTHS.findIndex(function (n) { return n.toLowerCase().indexOf((w ? w[2] : v[1]).toLowerCase()) === 0; }); }
    else return null;
    if (m < 0 || m > 11) return null;
    iso = dayISO(+y, m, +d); return +iso.slice(8) === +d && +iso.slice(5, 7) === m + 1 ? iso : null;
  }
  function calOut(cal, iso) { var min = cal.getAttribute('data-min'), max = cal.getAttribute('data-max'); return !!(min && iso < min || max && iso > max); }
  function calDays(cal) { return cal.querySelectorAll('.cal-g [data-date]'); }
  function calShow(cal) {
    var y = +cal.__day.slice(0, 4), m = +cal.__day.slice(5, 7) - 1, first = dayISO(y, m, 1), at = dayAdd(first, -weekday(first)), grid = cal.querySelector('.cal-g'), had = grid.contains(doc.activeElement);
    var from = cal.__from, to = cal.__to || cal.__over || from, now = today(), low = to < from ? to : from, high = to < from ? from : to;
    cal.querySelector('.cal-t').textContent = MONTHS[m] + ' ' + y;
    grid.setAttribute('aria-label', MONTHS[m] + ' ' + y);
    while (grid.children.length > 1) grid.lastChild.remove();
    do {
      var row = make('div'); row.setAttribute('role', 'row'); grid.append(row);
      for (var i = 0; i < 7; i++, at = dayAdd(at, 1)) {
        var c = make('span', at.slice(0, 7) === cal.__day.slice(0, 7) ? '' : 'o', String(+at.slice(8))), picked = !!from && (at === from || at === (cal.__to || from));
        c.setAttribute('role', 'gridcell'); c.setAttribute('data-date', at); c.setAttribute('aria-label', WEEK[i] + ' ' + dayName(at, true)); c.setAttribute('aria-selected', picked || !!cal.__to && at > low && at < high);
        c.tabIndex = at === cal.__day ? 0 : -1;
        if (at === now) { c.classList.add('td'); c.setAttribute('aria-current', 'date'); }
        if (picked || from && at === to) c.classList.add('sl'); else if (from && at > low && at < high) c.classList.add('rg');
        if (calOut(cal, at)) c.setAttribute('aria-disabled', 'true');
        row.append(c);
      }
    } while (at.slice(0, 7) === cal.__day.slice(0, 7));
    if (had) grid.querySelector('[tabindex="0"]').focus();
  }
  function calSet(cal, v) {
    v = [].concat(v || []); cal.__over = null;
    if (v[1] && v[1] < v[0]) v.reverse();
    cal.__from = v[0] || ''; cal.__to = cal.hasAttribute('data-range') ? v[1] || v[0] || '' : ''; if (v[0]) cal.__day = v[0];
    calShow(cal);
  }
  function calGo(cal, iso) { cal.__day = iso; if (cal.__from && !cal.__to && cal.hasAttribute('data-range')) cal.__over = iso; calShow(cal); }
  function calPick(cal, iso) {
    if (calOut(cal, iso)) return;
    var f = floatOf(cal); keep(cal); cal.__day = iso;
    if (cal.hasAttribute('data-range') && !(cal.__from && !cal.__to)) { cal.__from = iso; cal.__to = ''; cal.__over = null; calShow(cal); return; } // the other end is still to come
    if (cal.hasAttribute('data-range')) calSet(cal, [cal.__from, iso]); else calSet(cal, iso);
    if (f) { var inp = calField(f.key); if (inp) calWrite(cal, inp, true); floatClose(cal); }
    changed(cal);
  }
  // The field that the button of a calendar stands in.
  function calField(key) { var box = closest(key, '.iw'); return box && box.querySelector('input'); }
  function calWrite(cal, inp, tells) {
    inp.value = [].concat(valueGet(cal)).filter(Boolean).map(function (d) { return dayName(d); }).join(' to '); inp.removeAttribute('aria-invalid');
    if (tells) { inp.dispatchEvent(new Event('input', { bubbles: true })); inp.__ours = true; changed(inp); inp.__ours = false; }
  }
  function calRead(cal, inp) {
    var text = inp.value.trim(), all = text ? text.split(/\s+to\s+|\s+\u2013\s+/).map(dayRead) : [], ok = all.length <= (cal.hasAttribute('data-range') ? 2 : 1) && all.every(function (d) { return d && !calOut(cal, d); });
    keep(cal); calSet(cal, ok ? all : []); if (ok) calWrite(cal, inp); else inp.setAttribute('aria-invalid', 'true');
  }
  doc.addEventListener('change', function (e) {
    var inp = e.target, key = !inp.__ours && inp.matches && inp.matches('.iw input') && closest(inp, '.iw').querySelector('[aria-haspopup=dialog]'), cal = key && opened(key);
    if (cal && cal.matches('.cal')) { change(cal, function () { calRead(cal, inp); }); }
  });
  each('cal', function (cal) {
    var h = cal.querySelector('.cal-h'), g = cal.querySelector('.cal-g'); if (!h || !g) return;
    var t = Array.prototype.find.call(h.childNodes, function (n) { return n.nodeType === 3 && /\S/.test(n.textContent); }), title = h.querySelector('.cal-t');
    if (!title) { title = make('span', 'cal-t', t ? t.textContent.trim() : ''); if (t) t.replaceWith(title); else h.insertBefore(title, h.lastElementChild); }
    title.setAttribute('aria-live', 'polite');
    // What is drawn is where it starts: its month, and the days that are filled.
    var w = title.textContent.split(' '), first = w[1] ? dayISO(+w[1], Math.max(0, MONTHS.indexOf(w[0])), 1) : today(), drawn = Array.prototype.filter.call(g.querySelectorAll('.sl:not([data-date])'), function (d) { return !d.classList.contains('o'); }).map(function (d) { return first.slice(0, 8) + d.textContent.padStart(2, '0'); });
    if (drawn.length > 1) cal.setAttribute('data-range', '');
    if (!g.querySelector('.cal-w')) {
      var row = make('div', 'cal-w'); row.setAttribute('role', 'row'); g.textContent = ''; g.append(row);
      WEEK.forEach(function (d) { var b = make('b', '', d.slice(0, 2).toUpperCase()); b.setAttribute('role', 'columnheader'); b.setAttribute('aria-label', d); row.append(b); });
    }
    g.setAttribute('role', 'grid');
    cal.__day = first; if (today().slice(0, 7) === first.slice(0, 7)) cal.__day = today();
    calSet(cal, cal.hasAttribute('data-value') ? cal.getAttribute('data-value').split('/').filter(Boolean) : drawn);
    h.addEventListener('click', function (e) { var b = closest(e.target, 'button'); if (b) calGo(cal, monthAdd(cal.__day, b === h.querySelector('button') ? -1 : 1)); });
    g.addEventListener('click', function (e) { var d = closest(e.target, '[data-date]'); if (d) calPick(cal, d.getAttribute('data-date')); });
    g.addEventListener('pointerover', function (e) {
      var d = closest(e.target, '[data-date]'); if (!d || !cal.__from || cal.__to || !cal.hasAttribute('data-range')) return;
      cal.__over = d.getAttribute('data-date'); var low = cal.__over < cal.__from ? cal.__over : cal.__from, high = cal.__over < cal.__from ? cal.__from : cal.__over;
      calDays(cal).forEach(function (c) { var at = c.getAttribute('data-date'); c.classList.toggle('sl', at === low || at === high); c.classList.toggle('rg', at > low && at < high); });
    });
    g.addEventListener('keydown', function (e) {
      var d = closest(e.target, '[data-date]'), at = d && d.getAttribute('data-date'), far = e.shiftKey ? 12 : 1; if (!d || e.ctrlKey || e.metaKey || e.altKey) return;
      var to = { ArrowLeft: function () { return dayAdd(at, -1); }, ArrowRight: function () { return dayAdd(at, 1); }, ArrowUp: function () { return dayAdd(at, -7); }, ArrowDown: function () { return dayAdd(at, 7); }, Home: function () { return dayAdd(at, -weekday(at)); }, End: function () { return dayAdd(at, 6 - weekday(at)); }, PageUp: function () { return monthAdd(at, -far); }, PageDown: function () { return monthAdd(at, far); } }[e.key];
      if (to) calGo(cal, to()); else if (e.key === 'Enter' || e.key === ' ') calPick(cal, at); else return;
      e.preventDefault(); e.stopPropagation();
    });
  });

  // .tlist: times in steps of data-step minutes (15) from data-from to data-to, as 09:30. data-clock="12" writes them as 9:30 AM.
  function timePick(el, o) {
    Array.prototype.forEach.call(el.children, function (c) { var on = c === o; c.classList.toggle('sl', on); c.setAttribute('aria-selected', on); c.tabIndex = on || !o && c === el.firstElementChild ? 0 : -1; });
    if (o && el.clientHeight) el.scrollTop = o.offsetTop - el.offsetTop - (el.clientHeight - o.offsetHeight) / 2;
  }
  each('tlist', function (el) {
    var min = function (a, d) { var t = (el.getAttribute(a) || d).split(':'); return t[0] * 60 + +t[1]; }, step = +el.getAttribute('data-step') || 15, typed = '', t;
    if (!el.children.length) for (var m = min('data-from', '00:00'); m <= min('data-to', '23:59'); m += step) {
      var h = Math.floor(m / 60), mm = ':' + String(m % 60).padStart(2, '0'), o = make('span', '', el.getAttribute('data-clock') === '12' ? (h % 12 || 12) + mm + (h < 12 ? ' AM' : ' PM') : String(h).padStart(2, '0') + mm);
      o.setAttribute('data-value', String(h).padStart(2, '0') + mm); el.append(o);
    }
    el.setAttribute('role', 'listbox'); if (!el.hasAttribute('aria-label')) el.setAttribute('aria-label', 'Time');
    Array.prototype.forEach.call(el.children, function (c) { c.setAttribute('role', 'option'); });
    timePick(el, among(el.children, el.getAttribute('data-value')) || el.querySelector('.sl'));
    function pick(c) { change(el, function () { timePick(el, c); }); c.focus({ preventScroll: true }); }
    el.addEventListener('click', function (e) { var c = closest(e.target, '.tlist>*'); if (c) pick(c); });
    el.addEventListener('keydown', function (e) {
      var all = Array.prototype.slice.call(el.children), i = all.indexOf(e.target), to = { ArrowDown: all[i + 1], ArrowUp: all[i - 1], Home: all[0], End: all[all.length - 1] }[e.key];
      if (/^[\d:]$/.test(e.key)) { clearTimeout(t); t = setTimeout(function () { typed = ''; }, 800); typed += e.key; to = all.filter(function (c) { return c.textContent.indexOf(typed) === 0; })[0]; }
      else if (!/^(Arrow(Up|Down)|Home|End)$/.test(e.key)) return;
      e.preventDefault(); if (to) pick(to);
    });
  });

  // ---- Finding in a list ------------------------------------------------------------
  // The rows whose text has every word, in any order. The words are marked in the first <b> of a row.
  function markWords(b, words) {
    var text = b.textContent, low = text.toLowerCase(), hits = [], at = 0;
    words.forEach(function (w) { var i = low.indexOf(w); if (i >= 0) hits.push([i, i + w.length]); });
    b.textContent = '';
    hits.sort(function (x, y) { return x[0] - y[0]; }).forEach(function (h) { if (h[0] < at) h[0] = at; if (h[1] <= at) return; b.append(text.slice(at, h[0]), make('mark', '', text.slice(h[0], h[1]))); at = h[1]; });
    b.append(text.slice(at));
  }
  function findRows(rows, text, takes) {
    var words = text.toLowerCase().split(/\s+/).filter(Boolean);
    return rows.filter(function (r) {
      var b = r.querySelector('b'), all = (r.textContent + ' ' + (r.getAttribute('data-words') || '')).toLowerCase(), on = words.every(function (w) { return all.indexOf(w) >= 0; }) && (!takes || takes(r));
      r.hidden = !on; if (b) markWords(b, on ? words : []); return on;
    });
  }
  // The active row of a field that keeps the focus.
  var rowIds = 0;
  function rowActive(inp, rows, row) {
    rows.forEach(function (r) { r.classList.toggle('on', r === row); });
    if (!row) { inp.removeAttribute('aria-activedescendant'); return; }
    if (!row.id) row.id = 'vs-row-' + ++rowIds;
    inp.setAttribute('aria-activedescendant', row.id); row.scrollIntoView({ block: 'nearest' });
  }
  function rowStep(rows, now, k) {
    var i = rows.indexOf(now), n = rows.length;
    return k === 'ArrowDown' ? rows[(i + 1) % n] : k === 'ArrowUp' ? rows[(i < 1 ? n : i) - 1] : k === 'Home' ? rows[0] : k === 'End' ? rows[n - 1] : null;
  }
  function comboField(inp, list) {
    if (!list.id) list.id = 'vs-list-' + ++rowIds;
    [['role', 'combobox'], ['autocomplete', 'off'], ['aria-autocomplete', 'list'], ['aria-controls', list.id]].forEach(function (a) { inp.setAttribute(a[0], a[1]); });
  }

  // ---- Combobox ---------------------------------------------------------------------
  // .cb7: a text field over a listbox. Typing filters it, Enter picks. With aria-multiselectable on the list and the
  // class tags on the field several can be picked, each as a chip. For a list from a server listen to vs:query, which
  // has the text, call preventDefault() and fill the list yourself, at once or later.
  function comboOf(el) { var list = el.querySelector('[role=listbox]'); return { inp: el.querySelector('.iw input'), box: el.querySelector('.iw'), list: list, many: list.getAttribute('aria-multiselectable') === 'true', rows: Array.prototype.slice.call(list.querySelectorAll('[role=option]')) }; }
  function comboOn(o) { return o.getAttribute('aria-selected') === 'true'; }
  function comboMark(o, on) { var ck = o.querySelector('.ck'); o.setAttribute('aria-selected', on); if (on && !ck) { ck = make('span', 'ck'); ck.innerHTML = CHECK; o.append(ck); } else if (!on && ck) ck.remove(); }
  function comboGet(el) { var c = comboOf(el), on = c.many ? tagsOf(c.box).map(function (t) { return t.__value; }) : c.rows.filter(comboOn).map(valueName); return c.many ? on : el.__pick ? el.__pick.value : on[0] || ''; }
  function comboSet(el, v) {
    var c = comboOf(el), want = [].concat(v == null ? [] : v).filter(function (x) { return x !== ''; });
    c.rows.forEach(function (o) { comboMark(o, want.indexOf(valueName(o)) >= 0); });
    var picks = want.map(function (x) { var o = among(c.rows, x); return { value: x, name: o ? nameOf(o) : x }; });
    if (!c.many) { el.__pick = picks[0] || null; c.inp.value = el.__pick ? el.__pick.name : ''; return; }
    tagsOf(c.box).forEach(function (t) { t.remove(); });
    picks.forEach(function (p) { addTag(c.inp, p.name); var all = tagsOf(c.box); all[all.length - 1].__value = p.value; });
  }
  function comboShow(el, text) {
    var c = comboOf(el), ev = new CustomEvent('vs:query', { bubbles: true, cancelable: true, detail: { text: text } }), theirs = !el.dispatchEvent(ev);
    if (theirs) c = comboOf(el); el.__theirs = theirs;
    comboRows(el, theirs ? '' : text);
    if (!floatOf(c.list)) floatOpen(c.list, { at: c.box, key: c.inp, hold: c.box, wide: true });
    comboActive(el);
  }
  function comboRows(el, text) {
    var c = comboOf(el), left = findRows(c.rows, text), none = c.list.querySelector('.cb7-n');
    if (!left.length && !none) { none = make('div', 'cb7-n', 'Nothing found'); none.setAttribute('role', 'status'); c.list.append(none); }
    if (none) none.hidden = left.length > 0;
    c.rows.forEach(function (o) { if (!o.hasAttribute('aria-selected')) o.setAttribute('aria-selected', false); });
    el.__left = left.filter(function (o) { return !disabled(o); });
  }
  function comboActive(el, row) { var c = comboOf(el), picked = !c.inp.value || el.__pick && c.inp.value === el.__pick.name ? el.__left.filter(comboOn)[0] : null; rowActive(c.inp, c.rows, row || (c.many ? null : picked) || el.__left[0]); }
  function comboPick(el, o) {
    var c = comboOf(el), v = valueName(o), all = comboGet(el);
    if (disabled(o)) return;
    if (c.many) { change(el, function () { comboSet(el, all.indexOf(v) >= 0 ? all.filter(function (x) { return x !== v; }) : all.concat(v)); }); c.inp.value = ''; findRows(c.rows, ''); comboRows(el, ''); comboActive(el, o); place(floatOf(c.list) || { el: c.list, at: c.box, gap: 4, wide: true, x: 0, y: 0 }); }
    else { change(el, function () { comboSet(el, v); }); floatClose(c.list); }
  }
  // Text that is no option goes back to the one that is picked, no text picks none.
  function comboEnd(el) {
    var c = comboOf(el); floatClose(c.list);
    if (c.many) c.inp.value = ''; else if (!c.inp.value.trim()) change(el, function () { comboSet(el, ''); }); else c.inp.value = el.__pick ? el.__pick.name : '';
  }
  each('cb7', function (el) {
    var c = el.querySelector('.iw input') && el.querySelector('[role=listbox]') && comboOf(el); if (!c) return;
    var on = c.rows.filter(comboOn); comboField(c.inp, c.list); c.inp.setAttribute('aria-expanded', !c.list.hidden);
    if (c.list.hidden) { c.rows.forEach(function (o) { comboMark(o, comboOn(o)); }); if (on.length) comboSet(el, on.map(valueName)); }
    el.addEventListener('input', function (e) { if (e.target === comboOf(el).inp) comboShow(el, e.target.value.trim()); });
    c.list.addEventListener('mousedown', function (e) { e.preventDefault(); }); // the field keeps the focus
    c.list.addEventListener('pointerover', function (e) { var o = closest(e.target, '[role=option]'); if (o && el.__left && el.__left.indexOf(o) >= 0 && e.pointerType === 'mouse') rowActive(c.inp, comboOf(el).rows, o); });
    el.addEventListener('click', function (e) {
      var o = closest(e.target, '[role=option]'), chip = closest(e.target, '.chip'), k = comboOf(el);
      if (o) { comboPick(el, o); k.inp.focus(); }
      else if (chip) { if (closest(e.target, 'button')) { change(el, function () { comboSet(el, comboGet(el).filter(function (v) { return v !== chip.__value; })); }); k.inp.focus(); } }
      else if (closest(e.target, '.iw') && !floatOf(k.list) && !disabled(k.box)) { k.inp.focus(); comboShow(el, ''); }
      else return;
      e.stopPropagation();
    });
    el.addEventListener('focusout', function () { setTimeout(function () { if (!el.contains(doc.activeElement)) comboEnd(el); }); });
    el.addEventListener('keydown', function (e) {
      var k = comboOf(el), open = !!floatOf(k.list), now = k.rows.filter(function (o) { return o.id && o.id === k.inp.getAttribute('aria-activedescendant'); })[0], to; if (e.target !== k.inp || e.ctrlKey || e.metaKey) return;
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); if (!open) comboShow(el, ''); else if ((to = rowStep(el.__left, now, e.key))) comboActive(el, to); }
      else if (e.key === 'Enter' && open) { e.preventDefault(); e.stopPropagation(); if (now) comboPick(el, now); }
      else if (e.key === 'Backspace' && k.many && !k.inp.value) { e.stopPropagation(); change(el, function () { comboSet(el, comboGet(el).slice(0, -1)); }); }
      else if ((e.key === ',' || e.key === 'Enter') && k.many) e.stopPropagation(); // those would add a tag
    });
    // Rows that a page brings later.
    new MutationObserver(function () { if (el.__theirs && floatOf(c.list) && comboOf(el).rows.some(function (o) { return !o.hasAttribute('aria-selected'); })) { comboRows(el, ''); comboActive(el); } }).observe(c.list, { childList: true });
  });
  KINDS.unshift(['.cb7', comboGet, comboSet]);

  // ---- CommandPalette ---------------------------------------------------------------
  // <dialog class="cp7">: data-keys="Ctrl K" opens it from anywhere (⌘ K on a Mac), and so do a button with aria-controls and
  // a search field with data-opens. Its commands are the rows in it, or vsPalette.set(palette, [{ group, title, hint, keys, words, icon,
  // scope, disabled, run }]). It closes before the command runs. A .cp7-scope button keeps to the rows of its data-scope; Tab turns it.
  function palRows(p) { return Array.prototype.slice.call(p.querySelectorAll('.cp7-i')); }
  function palShow(p, row) {
    var inp = p.querySelector('.cp7-q'), list = p.querySelector('.cp7-l'), rows = palRows(p), chip = p.querySelector('.cp7-scope[data-scope]'), say = p.querySelector('.cp7-ft .n'), none = list.querySelector('.cp7-n');
    var scope = chip && chip.getAttribute('aria-pressed') === 'true' ? chip.getAttribute('data-scope') : '', left = findRows(rows, inp.value, function (r) { return !scope || r.getAttribute('data-scope') === scope; });
    list.querySelectorAll('.cp7-g').forEach(function (g) { var n = 0, r = g; while ((r = r.nextElementSibling) && !r.matches('.cp7-g')) if (r.matches('.cp7-i') && !r.hidden) n++; g.hidden = !n; var em = g.querySelector('em'); if (em) em.textContent = n; });
    if (!left.length && !none) list.append(none = make('div', 'cp7-n', 'Nothing found')); if (none) none.hidden = left.length > 0;
    if (say) say.textContent = left.length ? left.length + (left.length > 1 ? ' results' : ' result') : 'No results';
    p.__left = left.filter(function (r) { return !disabled(r); }); palActive(p, row || p.__left[0]);
  }
  function palActive(p, row) { var rows = palRows(p); rowActive(p.querySelector('.cp7-q'), rows, row); rows.forEach(function (r) { r.setAttribute('aria-selected', r === row); }); }
  function palOpen(p, text) {
    var inp = p.querySelector('.cp7-q'); if (dialogs.indexOf(p) >= 0) return;
    dialogOpen(p, { outside: true }); inp.value = text || ''; inp.focus(); palShow(p); p.querySelector('.cp7-l').scrollTop = 0;
  }
  function palSet(p, all) {
    var list = p.querySelector('.cp7-l'), last = null; list.textContent = '';
    all.forEach(function (c) {
      if (c.group && c.group !== last) { var g = make('div', 'cp7-g'); g.append(make('span', '', c.group), make('em')); list.append(g); last = c.group; }
      var row = make('div', 'cp7-i'), t = make('span', 'cp7-t'), k = make('span', 'cp7-k'), svg = doc.createElementNS('http://www.w3.org/2000/svg', 'svg'), use = doc.createElementNS('http://www.w3.org/2000/svg', 'use');
      row.setAttribute('role', 'option'); if (c.disabled) row.setAttribute('aria-disabled', 'true'); if (c.words) row.setAttribute('data-words', c.words); if (c.scope) row.setAttribute('data-scope', c.scope);
      svg.setAttribute('class', 'i'); svg.setAttribute('aria-hidden', 'true'); if (c.icon) { use.setAttribute('href', c.icon); svg.append(use); }
      t.append(make('b', '', c.title)); if (c.hint) t.append(make('small', '', c.hint));
      (c.keys || '').split(' ').filter(Boolean).forEach(function (n) { k.append(make('kbd', 'kbd', n)); });
      row.append(svg, t, k); row.__run = c.run; list.append(row);
    });
    palReady(p); palShow(p);
  }
  // The row that Enter runs says so in the place of its keys.
  function palReady(p) { palRows(p).forEach(function (r) { var k = r.querySelector('.cp7-k'); if (k && !k.querySelector('.cp7-run')) { var run = make('span', 'cp7-run', 'Run'); run.append(make('kbd', 'kbd', '\u21b5')); k.append(run); } }); }
  var pals = doc.getElementsByClassName('cp7');
  each('cp7', function (p) {
    var inp = p.querySelector('input.cp7-q'), list = p.querySelector('.cp7-l'); if (!inp || !p.matches('dialog')) return;
    comboField(inp, list); inp.setAttribute('aria-expanded', 'true'); if (!list.hasAttribute('aria-label')) list.setAttribute('aria-label', 'Results'); palReady(p); palShow(p);
    inp.addEventListener('input', function () { palShow(p); });
    list.addEventListener('mousedown', function (e) { e.preventDefault(); });
    list.addEventListener('pointermove', function (e) { var r = closest(e.target, '.cp7-i'); if (r && !r.classList.contains('on') && !disabled(r)) palActive(p, r); });
    function turn(chip) { chip.setAttribute('aria-pressed', chip.getAttribute('aria-pressed') !== 'true'); palShow(p); inp.focus(); }
    p.addEventListener('click', function (e) { var chip = closest(e.target, '.cp7-scope'); if (chip) { e.stopPropagation(); turn(chip); } });
    inp.addEventListener('keydown', function (e) {
      var now = p.querySelector('.cp7-i.on'), chip = p.querySelector('.cp7-scope[data-scope]'), to = !e.ctrlKey && !e.metaKey && rowStep(p.__left, now, e.key);
      if (to) palActive(p, to); else if (e.key === 'Enter') { if (now) now.click(); } else if (e.key === 'Tab' && !e.shiftKey && chip) turn(chip); else return;
      e.preventDefault();
    });
  });
  // Closed first, so that the command finds the focus where it was.
  doc.addEventListener('click', function (e) {
    var row = closest(e.target, 'dialog.cp7[open] .cp7-i'); if (!row) return;
    if (disabled(row)) { e.preventDefault(); e.stopPropagation(); return; }
    closest(row, 'dialog').close(''); if (row.__run) row.__run();
  }, true);
  function keysPressed(text, e) {
    var names = (text || '').toLowerCase().split(' ').filter(Boolean), key = names.pop(), has = function (n) { return names.indexOf(n) >= 0; };
    return !!key && key === (e.key || '').toLowerCase() && has('ctrl') === (e.ctrlKey || e.metaKey) && has('alt') === e.altKey && has('shift') === e.shiftKey;
  }
  doc.addEventListener('keydown', function (e) {
    if (!pals.length || e.repeat) return;
    var p = Array.prototype.filter.call(pals, function (d) { return d.matches('dialog[data-keys]') && keysPressed(d.getAttribute('data-keys'), e); })[0]; if (!p) return;
    e.preventDefault(); e.stopPropagation(); if (p.open) p.close(''); else palOpen(p);
  }, true);
  // A search field that is the door to a palette.
  function palDoor(box) { var id = box && box.getAttribute('data-opens'), p = id && doc.getElementById(id); return p && p.matches('dialog.cp7') ? p : null; }
  doc.addEventListener('click', function (e) { var p = palDoor(closest(e.target, '.srch[data-opens]')); if (p) palOpen(p); });
  doc.addEventListener('input', function (e) { var p = palDoor(closest(e.target, '.srch[data-opens]')); if (p) { var text = e.target.value; e.target.value = ''; searchShow(closest(e.target, '.srch')); palOpen(p, text); } });
  window.vsPalette = { set: palSet, open: palOpen };

  // ---- UnitField ---------------------------------------------------------------------
  // .nm7: a number with its unit. An <input type="number"> brings its min, max and step.
  function unitBy(b) {
    var inp = closest(b, '.nm7').querySelector('input'), up = b.getAttribute('aria-label') !== 'Less', was = inp.value; if (disabled(inp)) return;
    if (inp.type === 'number') { if (up) inp.stepUp(); else inp.stepDown(); } else inp.value = String((parseFloat(was) || 0) + (up ? 1 : -1));
    if (inp.value !== was) { inp.dispatchEvent(new Event('input', { bubbles: true })); changed(inp); }
  }
  repeats('.nm7 .st button', unitBy);
  each('nm7', function (el) { el.querySelectorAll('.st button').forEach(function (b) { b.tabIndex = -1; }); }); // the arrow keys do it in the field
  doc.addEventListener('change', function (e) {
    var i = e.target; if (!i.matches || !i.matches('.nm7 input[type=number]') || !i.value) return;
    if (i.max !== '' && +i.value > +i.max) i.value = i.max; if (i.min !== '' && +i.value < +i.min) i.value = i.min;
  }, true);

  // ---- PathField ----------------------------------------------------------------------
  // .pt7: Browse sends vs:browse with the path and set(path), for vsFiles.open or the dialog of the computer.
  function pathSet(el, path) { var i = el.querySelector('input'); i.value = i.title = path; i.dispatchEvent(new Event('input', { bubbles: true })); changed(i); }
  each('pt7', function (el) {
    var i = el.querySelector('input'), b = el.querySelector('.btn'); if (!i || !b) return;
    i.title = i.value; i.addEventListener('input', function () { i.title = i.value; });
    b.addEventListener('click', function () { if (!disabled(b)) tell(el, 'vs:browse', { path: i.value, set: function (p) { pathSet(el, p); } }); });
  });

  // ---- ShortcutRecorder ----------------------------------------------------------------
  // button.rc7: a press listens for the next keys. Esc keeps the old ones, Backspace takes them away. data-value is Ctrl+Shift+K.
  var KEYCAPS = { ArrowUp: '\u2191', ArrowDown: '\u2193', ArrowLeft: '\u2190', ArrowRight: '\u2192', Enter: '\u21b5', Meta: /Mac|iPhone|iPad/.test(navigator.platform) ? '\u2318' : 'Win', Delete: 'Del', Escape: 'Esc', PageUp: 'PgUp', PageDown: 'PgDn' };
  function recShow(el, on) {
    var v = el.getAttribute('data-value') || '', k = el.querySelector('.rc7-k'), r = el.querySelector('.rc7-r'), caps = v.split('+').filter(Boolean).map(function (n) { return KEYCAPS[n] || n; });
    k.textContent = on ? 'Press the keys' : caps.length ? '' : 'None'; if (!on) caps.forEach(function (n) { k.append(make('kbd', 'kbd', n)); });
    r.textContent = on ? '' : 'Change'; if (on) r.append(make('i'), 'Rec');
    el.classList.toggle('is-rec', !!on); el.setAttribute('aria-label', el.__label + ': ' + (on ? 'press the keys' : caps.join(' ') || 'None'));
  }
  function recKeys(e) {
    var k = e.key; if (/^(Control|Shift|Alt|AltGraph|Meta|Dead|Process|Unidentified)$/.test(k)) return '';
    var digit = /^Digit(\d)$/.exec(e.code || ''); k = digit ? digit[1] : k === ' ' ? 'Space' : k === '+' ? 'Plus' : k.length === 1 ? k.toUpperCase() : k;
    if (!e.ctrlKey && !e.altKey && !e.metaKey && !/^F\d+$/.test(k)) return '';
    return [e.ctrlKey && 'Ctrl', e.altKey && 'Alt', e.shiftKey && 'Shift', e.metaKey && 'Meta', k].filter(Boolean).join('+');
  }
  each('rc7', function (el) {
    if (!el.matches('button')) return;
    el.__label = el.getAttribute('aria-label') || 'Shortcut'; recShow(el);
    el.addEventListener('click', function () { recShow(el, !el.classList.contains('is-rec')); });
    el.addEventListener('blur', function () { recShow(el); });
    el.addEventListener('keydown', function (e) {
      if (!el.classList.contains('is-rec')) return;
      if (e.key === 'Tab') { recShow(el); return; }
      e.preventDefault(); e.stopPropagation(); // nothing else on the page hears them
      var bare = !e.ctrlKey && !e.altKey && !e.metaKey && !e.shiftKey, keys = recKeys(e);
      if (bare && e.key === 'Escape') recShow(el);
      else if (keys || bare && /^(Backspace|Delete)$/.test(e.key)) { change(el, function () { valueSet(el, keys); }); }
    });
  });
  KINDS.unshift(['.rc7', function (el) { return el.getAttribute('data-value') || ''; }, function (el, v) { el.setAttribute('data-value', v); recShow(el); }]);

  // ---- HoldButton -----------------------------------------------------------------------
  // .bk-hold with data-hold="1200": held that long by the pointer, Space or Enter it sends vs:hold. Who can't hold a
  // button, as with a screen reader, presses twice.
  each('bk-hold', function (b) {
    if (!b.hasAttribute('data-hold')) return;
    var label = b.querySelector('span'), text = label.innerHTML, fill = b.querySelector('.f'), t, armed;
    if (!fill) { fill = make('span', 'f'); fill.setAttribute('aria-hidden', 'true'); fill.innerHTML = text; b.append(fill); }
    function stop() { clearTimeout(t); b.classList.remove('is-held'); }
    function rest() { clearTimeout(armed); armed = 0; label.innerHTML = text; }
    function start() { if (disabled(b) || b.classList.contains('is-held')) return; var ms = +b.getAttribute('data-hold') || 1200; b.style.setProperty('--hold', ms + 'ms'); b.classList.add('is-held'); t = setTimeout(function () { stop(); rest(); tell(b, 'vs:hold'); }, ms); }
    b.addEventListener('pointerdown', function (e) { if (!e.button) start(); });
    ['pointerup', 'pointerleave', 'pointercancel', 'blur', 'contextmenu'].forEach(function (n) { b.addEventListener(n, stop); });
    b.addEventListener('keydown', function (e) { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); if (!e.repeat) start(); } });
    b.addEventListener('keyup', function (e) { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); stop(); } });
    b.addEventListener('click', function (e) {
      e.preventDefault(); if (e.detail || disabled(b)) return;
      if (armed) { rest(); tell(b, 'vs:hold'); return; }
      label.textContent = 'Press again to confirm'; armed = setTimeout(rest, 5000);
    });
  });

  // ---- ConfirmButton ---------------------------------------------------------------------
  // A button with data-confirm gives its place to the .b7-cf after it, which asks. Any button in that brings it back.
  function askClose(ask, back) { if (ask.hidden) return; ask.hidden = true; ask.__key.hidden = false; if (back) ask.__key.focus(); }
  doc.addEventListener('click', function (e) {
    var b = closest(e.target, '[data-confirm]'), ask = b && b.nextElementSibling, done = closest(e.target, '.b7-cf button');
    if (done && closest(done, '.b7-cf').__key) { var box = closest(done, '.b7-cf'); askClose(box, box.contains(doc.activeElement) || doc.activeElement === doc.body); return; }
    if (!ask || !ask.matches('.b7-cf') || disabled(b)) return;
    ask.__key = b; b.hidden = true; ask.hidden = false; ask.querySelector('button').focus();
  });
  doc.addEventListener('keydown', function (e) { var ask = e.key === 'Escape' && closest(e.target, '.b7-cf'); if (ask && ask.__key) { e.preventDefault(); askClose(ask, true); } });
  doc.addEventListener('focusin', function (e) { doc.querySelectorAll('.b7-cf:not([hidden])').forEach(function (ask) { if (ask.__key && !ask.contains(e.target)) askClose(ask); }); });

  // ---- TextArea ---------------------------------------------------------------------------
  // It grows with its text up to 320 px, unless a person has given it a height. .cnt-r with data-limit counts.
  function areaGrow(t) {
    if (t.style.height && t.style.height !== t.__height || !t.offsetWidth) return;
    t.style.height = 'auto'; var h = Math.min(320, Math.max(t.offsetHeight, t.scrollHeight + t.offsetHeight - t.clientHeight));
    t.style.height = t.__height = h + 'px'; t.style.overflowY = h < 320 ? 'hidden' : 'auto';
  }
  function areaCount(n) {
    var t = closest(n, '.fld') && closest(n, '.fld').querySelector('textarea,input'), max = +n.getAttribute('data-limit'), over; if (!t || !max) return;
    over = t.value.length > max; n.textContent = t.value.length + ' / ' + max; n.classList.toggle('over', over);
    if (over) t.setAttribute('aria-invalid', 'true'); else t.removeAttribute('aria-invalid');
  }
  eachOf(doc.getElementsByTagName('textarea'), 'area', function (t) { if (closest(t, '.iw')) areaGrow(t); });
  each('cnt-r', areaCount);
  doc.addEventListener('input', function (e) { var t = e.target, n = closest(t, '.fld') && closest(t, '.fld').querySelector('.cnt-r'); if (t.matches && t.matches('.iw textarea')) areaGrow(t); if (n) areaCount(n); });
  doc.addEventListener('focusin', function (e) { if (e.target.matches && e.target.matches('.iw textarea')) areaGrow(e.target); });

  // ---- Table --------------------------------------------------------------------------------
  // .dtb: a header with aria-sort sorts. vs:sort comes first, with the column, its name and the direction; preventDefault()
  // leaves the rows to the page. data-sort on a cell is what it is sorted by. data-resize on the table: its columns can be
  // dragged wider. The checkboxes of the first column choose rows, the one in the header all of them.
  function cellKey(tr, i) { var c = tr.cells[i]; return !c ? '' : c.hasAttribute('data-sort') ? c.getAttribute('data-sort') : c.textContent.trim(); }
  function tableSort(tb, th, dir) {
    var i = th.cellIndex, sign = dir === 'descending' ? -1 : 1;
    Array.prototype.forEach.call(tb.tBodies, function (body) {
      var all = Array.prototype.map.call(body.rows, function (tr) { var k = cellKey(tr, i), m = /^[$\u20ac\u00a3\u00a5\s]*([-\u2212+]?[\d,]*\.?\d+)\s*(\D*)$/.exec(k); return { tr: tr, k: k, n: m ? parseFloat(m[1].replace(/,/g, '').replace('\u2212', '-')) : NaN, unit: m ? m[2] : '' }; });
      var some = all.filter(function (r) { return r.k; }), num = some.every(function (r) { return !isNaN(r.n) && r.unit === some[0].unit; });
      all.sort(function (a, b) { return !a.k || !b.k ? !a.k - !b.k : sign * (num ? a.n - b.n : a.k.localeCompare(b.k, undefined, { numeric: true, sensitivity: 'base' })); });
      body.append.apply(body, all.map(function (r) { return r.tr; }));
    });
  }
  function tableWide(tb, th, by) {
    var all = tb.tHead.rows[0].cells;
    if (tb.style.tableLayout !== 'fixed') { var w = Array.prototype.map.call(all, function (c) { return c.offsetWidth; }); Array.prototype.forEach.call(all, function (c, i) { c.style.boxSizing = 'border-box'; c.style.width = w[i] + 'px'; }); tb.style.tableLayout = 'fixed'; }
    th.style.width = Math.max(48, parseFloat(th.style.width) + by) + 'px';
    tb.style.width = Array.prototype.reduce.call(all, function (n, c) { return n + parseFloat(c.style.width); }, 0) + 'px';
    th.querySelector('.dtb-w').setAttribute('aria-valuenow', Math.round(parseFloat(th.style.width)));
  }
  function tableGrips(tb) {
    if (!tb.hasAttribute('data-resize') || !tb.tHead) return;
    Array.prototype.slice.call(tb.tHead.rows[0].cells, 0, -1).forEach(function (th) {
      if (!th.textContent.trim() || th.querySelector('.dtb-w')) return;
      var g = make('span', 'dtb-w'), name = th.textContent.trim(); th.append(g);
      [['role', 'separator'], ['aria-orientation', 'vertical'], ['aria-label', 'Width of ' + name], ['aria-valuenow', th.offsetWidth], ['aria-valuemin', 48], ['tabindex', 0]].forEach(function (a) { g.setAttribute(a[0], a[1]); });
      g.addEventListener('click', function (e) { e.stopPropagation(); });
      g.addEventListener('pointerdown', function (e) {
        if (e.button) return; var x = e.clientX; e.preventDefault(); g.focus(); g.classList.add('on');
        function move(ev) { tableWide(tb, th, ev.clientX - x); x = ev.clientX; }
        function up() { g.classList.remove('on'); doc.removeEventListener('pointermove', move); doc.removeEventListener('pointerup', up); doc.removeEventListener('pointercancel', up); }
        doc.addEventListener('pointermove', move); doc.addEventListener('pointerup', up); doc.addEventListener('pointercancel', up);
      });
      g.addEventListener('keydown', function (e) { var d = { ArrowLeft: -8, ArrowRight: 8 }[e.key]; if (d) { e.preventDefault(); e.stopPropagation(); tableWide(tb, th, d); } });
    });
  }
  function tableRows(tb) { return Array.prototype.filter.call(tb.querySelectorAll('tbody tr'), function (tr) { return tr.cells[0] && tr.cells[0].querySelector('.cbx'); }); }
  function tableAll(tb) {
    var head = tb.querySelector('thead th:first-child .cbx'), rows = tableRows(tb), n = rows.filter(function (tr) { return tr.classList.contains('is-sel'); }).length; if (!head) return;
    checkSet(head, n > 0 && n === rows.length); if (n && n < rows.length) { head.classList.add('mid'); if (head.hasAttribute('aria-checked')) head.setAttribute('aria-checked', 'mixed'); }
  }
  each('dtb', function (tb) {
    if (!tb.tHead) return;
    tb.querySelectorAll('th[aria-sort]').forEach(function (th) {
      if (th.querySelector('button')) return;
      var b = make('button'); b.type = 'button'; while (th.firstChild) b.append(th.firstChild);
      if (!b.querySelector('svg')) b.insertAdjacentHTML('beforeend', icon('M6 9L12 15L18 9')); th.append(b);
    });
    tableGrips(tb); new MutationObserver(function () { tableGrips(tb); }).observe(tb, { attributes: true, attributeFilter: ['data-resize'] });
    tb.addEventListener('click', function (e) {
      var th = closest(e.target, 'th[aria-sort]'), was = th && th.getAttribute('aria-sort'); if (!th) return;
      var dir = was === 'ascending' ? 'descending' : was === 'descending' ? 'ascending' : th.classList.contains('r') ? 'descending' : 'ascending', button = th.querySelector('button');
      tb.querySelectorAll('th[aria-sort]').forEach(function (h) { h.setAttribute('aria-sort', h === th ? dir : 'none'); h.classList.toggle('srt', h === th); });
      if (tb.dispatchEvent(new CustomEvent('vs:sort', { bubbles: true, cancelable: true, detail: { column: th.cellIndex, name: button ? button.textContent.trim() : th.textContent.trim(), direction: dir } }))) tableSort(tb, th, dir);
    });
    tb.addEventListener('change', function (e) {
      var c = e.target, tr = closest(c, 'tr'); if (!c.matches('.cbx') || closest(c, 'td,th') !== tr.cells[0]) return;
      if (closest(tr, 'thead')) tableRows(tb).forEach(function (r) { var on = c.classList.contains('on'); checkSet(r.cells[0].querySelector('.cbx'), on); r.classList.toggle('is-sel', on); });
      else tr.classList.toggle('is-sel', c.classList.contains('on'));
      tableAll(tb);
    });
  });

  // ---- Tabs -----------------------------------------------------------------------------------
  // A tab with aria-controls shows that panel. The arrows go along the tabs, Home and End to the ends.
  function tabShow(list) {
    Array.prototype.forEach.call(list.children, function (t) {
      if (t.getAttribute('role') !== 'tab') return;
      var on = t.getAttribute('aria-selected') === 'true', id = t.getAttribute('aria-controls'), p = id && doc.getElementById(id); t.tabIndex = on ? 0 : -1; if (!p) return;
      p.hidden = !on; if (!t.id) t.id = id + '-tab'; if (!p.hasAttribute('aria-labelledby')) p.setAttribute('aria-labelledby', t.id);
    });
  }
  each('tabs', function (list) {
    if (list.getAttribute('role') !== 'tablist') return;
    list.querySelectorAll(':scope>button').forEach(function (b) { b.setAttribute('role', 'tab'); if (!b.hasAttribute('aria-selected')) b.setAttribute('aria-selected', 'false'); });
    if (list.classList.contains('v')) list.setAttribute('aria-orientation', 'vertical');
    tabShow(list);
  });

  // ---- TableOfContents --------------------------------------------------------------------------
  // .toc: the link of the section that is read is the current one. Its links point at the headings, as #install.
  var tocs = [], tocTick = 0;
  function tocMark(toc) {
    var all = Array.prototype.map.call(toc.querySelectorAll('a[href^="#"]'), function (a) { return { a: a, h: a.hash.length > 1 && doc.getElementById(decodeURIComponent(a.hash.slice(1))) }; }).filter(function (l) { return l.h; }), page = doc.scrollingElement, now = all[0]; if (!now) return;
    all.forEach(function (l) { if (l.h.getBoundingClientRect().top <= window.innerHeight / 4) now = l; });
    if (page.scrollHeight > page.clientHeight && page.scrollTop + page.clientHeight >= page.scrollHeight - 2) now = all[all.length - 1];
    all.forEach(function (l) { if (l === now) l.a.setAttribute('aria-current', 'true'); else l.a.removeAttribute('aria-current'); if (closest(toc, '.dc-toc')) l.a.classList.toggle('on', l === now); });
  }
  function tocAll() { if (tocs.length && !tocTick) tocTick = requestAnimationFrame(function () { tocTick = 0; tocs = tocs.filter(function (t) { return t.isConnected; }); tocs.forEach(tocMark); }); }
  ['toc', 'dc-toc'].forEach(function (n) { each(n, function (t) { tocs.push(t); tocAll(); }); });
  doc.addEventListener('scroll', tocAll, true); window.addEventListener('resize', tocAll);

  // ---- DiffView -----------------------------------------------------------------------------------
  // .diff: data-fold="3" folds what did not change, but for 3 lines beside each change. Buttons in its bar with
  // data-diff="next" and "prev" go from change to change, and data-diff="at" says which one it is.
  function diffLines(el) { return Array.prototype.filter.call(el.querySelectorAll('.l'), function (l) { return !l.classList.contains('fold'); }); }
  function diffFold(el) {
    var keepN = parseInt(el.getAttribute('data-fold'), 10), lines = diffLines(el), run = []; if (!(keepN >= 0)) return;
    function changes(l) { return l && l.matches('.add,.del'); }
    function end(after) {
      var from = run.length && changes(lines[lines.indexOf(run[0]) - 1]) ? keepN : 0, mid = run.slice(from, after ? run.length - keepN : run.length), f; run = []; if (mid.length < 2) return;
      f = make('span', 'l fold'); f.innerHTML = '<span class="g"><i>\u22ef</i><i>\u22ef</i><b></b></span>'; f.append(mid.length + ' unchanged lines');
      f.setAttribute('role', 'button'); f.setAttribute('aria-expanded', 'false'); f.tabIndex = 0; f.__lines = mid; mid[0].before(f); mid.forEach(function (l) { l.hidden = true; });
    }
    lines.forEach(function (l) { if (changes(l)) end(true); else run.push(l); }); end(false);
  }
  function foldSet(f, open) { f.setAttribute('aria-expanded', open); f.__lines.forEach(function (l) { l.hidden = !open; }); }
  each('diff', function (el) {
    diffFold(el);
    el.addEventListener('click', function (e) {
      var f = closest(e.target, '.fold'), b = closest(e.target, 'button[data-diff]'); if (f && f.__lines) { foldSet(f, f.getAttribute('aria-expanded') !== 'true'); return; } if (!b) return;
      // The first line of each run of changes.
      var lines = diffLines(el), all = lines.filter(function (l, i) { return l.matches('.add,.del') && !(lines[i - 1] && lines[i - 1].matches('.add,.del')); }), n = all.length, i = all.indexOf(el.querySelector('.l.at')), to = b.getAttribute('data-diff') === 'prev' ? (i < 1 ? n : i) - 1 : (i + 1) % n, say = el.querySelector('[data-diff=at]'), box = el.querySelector('pre'); if (!n) return;
      if (all[i]) all[i].classList.remove('at'); all[to].classList.add('at'); if (say) { say.setAttribute('role', 'status'); say.textContent = to + 1 + ' of ' + n; }
      if (box.scrollHeight > box.clientHeight) box.scrollTop += all[to].getBoundingClientRect().top - box.getBoundingClientRect().top - box.clientHeight / 3; else all[to].scrollIntoView({ block: 'center' });
    });
  });

  // ---- DataInspector --------------------------------------------------------------------------------
  // .ji: vsData.show(el, value, { open: 2 }) writes any value as rows, open so many levels deep. A row opens and shuts what
  // is in it, and copies its path, as sensors[0].name.
  function dataDepth(r) { return +r.style.getPropertyValue('--d') || 0; }
  function dataInside(r) { var out = [], d = dataDepth(r); while ((r = r.nextElementSibling) && (dataDepth(r) > d)) out.push(r); return { rows: out, end: r && dataDepth(r) === d && /^\s*[}\]]/.test(r.textContent) ? r : null }; }
  function dataStep(name) { return typeof name === 'number' ? '[' + name + ']' : /^[A-Za-z_$][\w$]*$/.test(name) ? '.' + name : '[' + JSON.stringify(name) + ']'; }
  function dataPath(r) {
    if (r.__path) return r.__path;
    var out = '', d = dataDepth(r), n = 0, k = r.querySelector('.k2'), up = r;
    if (d < 1) return '';
    while ((up = up.previousElementSibling) && dataDepth(up) >= d) if (dataDepth(up) === d && !/^\s*[}\]]/.test(up.textContent)) n++;
    out = up ? dataPath(up) : ''; return (out + dataStep(k ? k.textContent.replace(/^"|"$/g, '') : n)).replace(/^\./, '');
  }
  function dataOpen(r, open) {
    var tg = r.querySelector('.tg'), box = dataInside(r), shut = -1, more = r.querySelector('.ji-n'); if (!box.rows.length) return;
    tg.setAttribute('aria-expanded', open); tg.textContent = open ? '\u25be' : '\u25b8';
    box.rows.forEach(function (x) { var d = dataDepth(x), t = x.querySelector('.tg'); if (shut >= 0 && d <= shut) shut = -1; x.hidden = !open || shut >= 0; if (shut < 0 && t && t.getAttribute('aria-expanded') === 'false') shut = d; if (box.rows.indexOf(x) >= 0 && shut === d) x.hidden = !open; });
    if (box.end) box.end.hidden = !open;
    if (more) more.textContent = open ? '' : more.__text;
  }
  function dataReady(el) {
    Array.prototype.forEach.call(el.children, function (r) {
      var tg = r.querySelector('.tg'), cp = r.querySelector('.cp2'), k = r.querySelector('.k2'), box = tg && dataInside(r), n, last;
      if (cp && !cp.hasAttribute('role')) { cp.setAttribute('role', 'button'); cp.tabIndex = 0; cp.setAttribute('aria-label', 'Copy the path ' + dataPath(r)); }
      if (!tg || !box.rows.length || tg.hasAttribute('role')) return;
      n = box.rows.filter(function (x) { return dataDepth(x) === dataDepth(r) + 1 && !/^\s*[}\]]/.test(x.textContent); }).length; last = box.end ? box.end.textContent.trim() : '';
      if (!r.querySelector('.ji-n')) { var arr = last.charAt(0) === ']', more = make('span', 'ji-n'); more.__text = ' ' + n + (arr ? ' item' : ' key') + (n > 1 ? 's' : '') + ' ' + last; if (cp) cp.before(more); else r.append(more); }
      tg.setAttribute('role', 'button'); tg.tabIndex = 0; tg.setAttribute('aria-label', k ? k.textContent.replace(/"/g, '') : 'All'); tg.setAttribute('aria-expanded', 'true');
    });
  }
  function dataShow(el, value, o) {
    var open = o && o.open != null ? o.open : 2; el.textContent = '';
    function put(d, path, key, v, comma) {
      var r = make('div'), list = v !== null && typeof v === 'object' ? Object.keys(v) : null, arr = Array.isArray(v), ends = arr ? '[]' : '{}'; r.style.setProperty('--d', d); r.__path = path.replace(/^\./, ''); el.append(r);
      r.append(make('span', 'tg', list && list.length ? '\u25be' : '')); if (typeof key === 'string') r.append(make('span', 'k2', JSON.stringify(key)), ': ');
      if (!list) r.append(make('span', typeof v === 'string' ? 's2' : typeof v === 'number' ? 'n2' : 'b2', JSON.stringify(v) || String(v)), comma); else r.append(list.length ? ends.charAt(0) : ends + comma);
      if (path) { var cp = make('span', 'cp2'); cp.innerHTML = icon('M8 8H21.5V21.5H8ZM16 8V2.5H2.5V16H8'); r.append(cp); }
      if (!list || !list.length) return;
      list.forEach(function (k, i) { put(d + 1, path + dataStep(arr ? i : k), arr ? null : k, v[k], i < list.length - 1 ? ',' : ''); });
      var end = make('div'); end.style.setProperty('--d', d); end.append(make('span', 'tg'), ends.charAt(1) + comma); el.append(end);
    }
    put(0, '', null, value, ''); dataReady(el);
    Array.prototype.slice.call(el.children).reverse().forEach(function (r) { if (dataDepth(r) >= open) dataOpen(r, false); });
  }
  each('ji', function (el) {
    dataReady(el);
    el.addEventListener('click', function (e) {
      var tg = closest(e.target, '.tg[role=button]'), cp = closest(e.target, '.cp2'); if (tg) dataOpen(tg.parentElement, tg.getAttribute('aria-expanded') !== 'true'); if (!cp || cp.classList.contains('done')) return;
      if (navigator.clipboard) navigator.clipboard.writeText(dataPath(cp.parentElement)).catch(function () {}); flash(cp, 'done', ' ', 1200);
    });
  });
  window.vsData = { show: dataShow };

  // ---- CompareSlider -----------------------------------------------------------------------------------
  function splitPut(c, p) { var h = c.querySelector('.h'); p = Math.round(Math.max(0, Math.min(100, p))); c.style.setProperty('--x', p + '%'); h.setAttribute('aria-valuenow', p); h.setAttribute('aria-valuetext', p + '%'); }
  each('cmpr', function (c) {
    var h = c.querySelector('.h'), names = Array.prototype.map.call(c.querySelectorAll('.lb2'), function (l) { return l.textContent.trim(); }), x = Math.round(parseFloat(c.style.getPropertyValue('--x')) || 52); if (!h) return;
    [['role', 'slider'], ['tabindex', 0], ['aria-label', names.join(' and ') || 'Compare'], ['aria-valuemin', 0], ['aria-valuemax', 100], ['aria-valuenow', x], ['aria-valuetext', x + '%']].forEach(function (a) { if (!h.hasAttribute(a[0])) h.setAttribute(a[0], a[1]); });
    h.addEventListener('keydown', function (e) {
      var v = +h.getAttribute('aria-valuenow'), s = e.shiftKey ? 10 : 2, to = { ArrowLeft: v - s, ArrowDown: v - s, ArrowRight: v + s, ArrowUp: v + s, PageDown: v - 10, PageUp: v + 10, Home: 0, End: 100 }[e.key]; if (to === undefined) return;
      e.preventDefault(); splitPut(c, to); if (+h.getAttribute('aria-valuenow') !== v) changed(h);
    });
  });

  // ---- PixelCanvas --------------------------------------------------------------
  // .pxc: a picture that fits at zoom 1. The wheel zooms at the pointer, some buttons pan and the others draw.
  function pixSize(el) { var m = el.querySelector('.pxc-p>img,.pxc-p>canvas'); return { w: m && (m.naturalWidth || m.width) || 0, h: m && (m.naturalHeight || m.height) || 0 }; }
  // Where the picture is: how wide a pixel of it is, and its corner.
  function pixView(el) {
    var v = el.__view, s = pixSize(el), scale = Math.min(el.clientWidth / s.w, el.clientHeight / s.h) * v.zoom;
    if (!s.w || !s.h || !(scale > 0)) return null;
    return { zoom: v.zoom, scale: scale, left: (el.clientWidth - s.w * scale) / 2 + v.x, top: (el.clientHeight - s.h * scale) / 2 + v.y, w: s.w, h: s.h };
  }
  function pixPlace(el) {
    var v = el.__view; v.x = v.y = 0;
    var mid = pixView(el), p = el.querySelector('.pxc-p'), sq = 1; v.x = v.wantX; v.y = v.wantY;
    if (!mid) return;
    // Larger than its frame it covers all of it, smaller it stays inside.
    v.wantX = v.x = Math.max(-Math.abs(mid.left), Math.min(Math.abs(mid.left), v.x)); v.wantY = v.y = Math.max(-Math.abs(mid.top), Math.min(Math.abs(mid.top), v.y));
    var f = pixView(el), st = p.style;
    st.left = f.left + 'px'; st.top = f.top + 'px'; st.right = st.bottom = 'auto'; st.width = f.w * f.scale + 'px'; st.height = f.h * f.scale + 'px';
    while (sq * f.scale < 4) sq *= 2;
    st.setProperty('--px', f.scale + 'px'); st.setProperty('--sq', 2 * sq * f.scale + 'px');
    el.classList.toggle('lines', el.hasAttribute('data-grid') && f.scale >= 6);
    el.classList.toggle('tiny', f.scale * (window.devicePixelRatio || 1) < 1);
    tell(el, 'vs:view', { zoom: f.zoom, scale: f.scale, left: f.left, top: f.top });
  }
  function pixZoom(el, factor, atX, atY) {
    var f = pixView(el), v = el.__view, to; if (!f) return;
    to = Math.max(1, Math.min(+el.getAttribute('data-max') || 16, v.zoom * factor)); if (to < 1.001) to = 1;
    var by = to / v.zoom, scale = f.scale * by; if (by === 1) return;
    v.zoom = to; v.wantX = atX - (atX - f.left) * by - (el.clientWidth - f.w * scale) / 2; v.wantY = atY - (atY - f.top) * by - (el.clientHeight - f.h * scale) / 2;
    pixPlace(el);
  }
  function pixPan(el, x, y) { var v = el.__view, wasX = v.x, wasY = v.y; v.wantX = x; v.wantY = y; pixPlace(el); return v.x !== wasX || v.y !== wasY; }
  // The pixel under a point of the window, or with near the nearest one.
  function pixAt(el, e, near) {
    var f = pixView(el), r = el.getBoundingClientRect(); if (!f) return null;
    var x = Math.floor((e.clientX - r.left - el.clientLeft - f.left) / f.scale), y = Math.floor((e.clientY - r.top - el.clientTop - f.top) / f.scale);
    if (near) return { x: Math.max(0, Math.min(f.w - 1, x)), y: Math.max(0, Math.min(f.h - 1, y)) };
    return x >= 0 && y >= 0 && x < f.w && y < f.h ? { x: x, y: y } : null;
  }
  function pixStroke(el, phase) { var s = el.__stroke; tell(el, 'vs:stroke', { phase: phase, x: s.x, y: s.y, button: s.button }); }
  function pixStop(el, phase) { if (el.__stroke) { pixStroke(el, phase); el.__stroke = null; } el.__drag = null; el.classList.remove('panning'); }
  each('pxc', function (el) {
    el.__view = { zoom: 1, x: 0, y: 0, wantX: 0, wantY: 0 };
    el.addEventListener('load', function () { pixPlace(el); }, true); // of its images
    if (window.ResizeObserver) new ResizeObserver(function () { pixPlace(el); }).observe(el);
    new MutationObserver(function () { pixPlace(el); }).observe(el, { attributes: true, attributeFilter: ['data-grid', 'data-max', 'data-backdrop'] });
    pixPlace(el);
    el.addEventListener('wheel', function (e) {
      var r = el.getBoundingClientRect(); if (!e.deltaY || !pixView(el)) return;
      e.preventDefault(); pixZoom(el, Math.pow(1.25, -e.deltaY / (e.deltaMode ? 3 : 100)), e.clientX - r.left - el.clientLeft, e.clientY - r.top - el.clientTop);
    }, { passive: false });
    el.addEventListener('contextmenu', function (e) { e.preventDefault(); });
    el.addEventListener('pointerdown', function (e) {
      var pan = el.getAttribute('data-pan'), pans = e.button === 1 || pan === 'any' || e.button === 2 && pan !== 'middle', at = pixAt(el, e);
      if (el.__stroke || el.__drag) return;
      if (e.button === 1) e.preventDefault(); // no scrolling by the middle button
      if (pans) { el.__drag = { id: e.pointerId, x: e.clientX - el.__view.x, y: e.clientY - el.__view.y }; el.classList.add('panning'); }
      else if (at && (e.button === 0 || e.button === 2)) { el.__stroke = { id: e.pointerId, x: at.x, y: at.y, button: e.button }; pixStroke(el, 'start'); }
      else return;
      if (el.setPointerCapture && e.isTrusted) el.setPointerCapture(e.pointerId);
    });
    el.addEventListener('pointermove', function (e) {
      var s = el.__stroke, d = el.__drag, at = pixAt(el, e), was = el.__hover;
      if (d && d.id === e.pointerId) pixPan(el, e.clientX - d.x, e.clientY - d.y);
      if (s && s.id === e.pointerId) (e.getCoalescedEvents && e.getCoalescedEvents().length ? e.getCoalescedEvents() : [e]).forEach(function (c) {
        var to = pixAt(el, c, true); if (!el.__stroke || !to || to.x === s.x && to.y === s.y) return;
        s.x = to.x; s.y = to.y; pixStroke(el, 'move');
      });
      if (!at !== !was || at && (at.x !== was.x || at.y !== was.y)) { el.__hover = at; tell(el, 'vs:hover', at); }
    });
    el.addEventListener('pointerup', function (e) { var w = el.__stroke || el.__drag; if (w && w.id === e.pointerId && (w.button == null || w.button === e.button)) pixStop(el, 'end'); });
    el.addEventListener('pointercancel', function () { pixStop(el, 'cancel'); });
    el.addEventListener('lostpointercapture', function () { pixStop(el, 'cancel'); });
    el.addEventListener('pointerleave', function () { if (el.__hover) { el.__hover = null; tell(el, 'vs:hover', null); } });
    el.addEventListener('keydown', function (e) {
      var v = el.__view, k = e.key, x = el.clientWidth / 2, y = el.clientHeight / 2; if (e.target !== el || e.ctrlKey || e.metaKey || e.altKey) return;
      if (k === 'Escape') { if (!el.__stroke) return; pixStop(el, 'cancel'); }
      else if (k === '+' || k === '=') pixZoom(el, 1.25, x, y);
      else if (k === '-') pixZoom(el, 1 / 1.25, x, y);
      else if (k === '0') window.vsPixels.fit(el);
      else if (/^Arrow/.test(k)) { if (!pixPan(el, v.x + (k === 'ArrowLeft' ? 24 : k === 'ArrowRight' ? -24 : 0), v.y + (k === 'ArrowUp' ? 24 : k === 'ArrowDown' ? -24 : 0))) return; }
      else return;
      e.preventDefault(); e.stopPropagation();
    });
  });
  window.vsPixels = {
    view: pixView, refresh: pixPlace,
    set: function (el, o) { var v = el.__view; if (o.zoom) v.zoom = Math.max(1, Math.min(+el.getAttribute('data-max') || 16, o.zoom)); if (o.x != null) v.wantX = o.x; if (o.y != null) v.wantY = o.y; pixPlace(el); },
    fit: function (el) { window.vsPixels.set(el, { zoom: 1, x: 0, y: 0 }); },
  };

  // A press on box that follows the pointer until it is let go. at gets the place in box from 0 to 1.
  function follow(box, e, at) {
    if (e.button) return;
    e.preventDefault(); if (box.hasAttribute('tabindex')) box.focus();
    function move(ev) { if (ev.pointerId !== e.pointerId) return; var r = box.getBoundingClientRect(); at(r.width ? Math.max(0, Math.min(1, (ev.clientX - r.left) / r.width)) : 0, r.height ? Math.max(0, Math.min(1, (ev.clientY - r.top) / r.height)) : 0); }
    function up(ev) { if (ev.pointerId === e.pointerId) ['pointermove', 'pointerup', 'pointercancel'].forEach(function (n) { doc.removeEventListener(n, n === 'pointermove' ? move : up); }); }
    move(e); doc.addEventListener('pointermove', move); doc.addEventListener('pointerup', up); doc.addEventListener('pointercancel', up);
  }

  // ---- RangeSlider --------------------------------------------------------------
  // .sld.rng: two .th with aria-valuenow. An end stops at the other one.
  function rangeOf(el) { var t = el.querySelectorAll('.th'), n = function (a, d) { var v = t[0].getAttribute(a); return v == null ? d : +v; }; return { ends: t, min: n('aria-valuemin', 0), max: n('aria-valuemax', 100), start: +t[0].getAttribute('aria-valuenow'), end: +t[1].getAttribute('aria-valuenow') }; }
  function rangeSet(el, start, end) {
    var r = rangeOf(el), pc = function (v) { return r.max > r.min ? Math.max(0, Math.min(100, (v - r.min) / (r.max - r.min) * 100)) : 0; };
    if (!Number.isFinite(start) || !Number.isFinite(end)) return;
    var low = Math.min(start, end), high = Math.max(start, end);
    start = Math.max(r.min, Math.min(r.max, low));
    end = Math.max(r.min, Math.min(r.max, high));
    r.ends[0].setAttribute('aria-valuenow', start); r.ends[1].setAttribute('aria-valuenow', end);
    el.style.setProperty('--from', pc(start) + '%'); el.style.setProperty('--v', pc(end) - pc(start) + '%');
    if (start !== r.start || end !== r.end) tell(el, 'vs:range', { start: start, end: end });
  }
  function rangePut(el, i, v) {
    var r = rangeOf(el), step = +el.getAttribute('data-step') || 0;
    if (step > 0 && Number.isFinite(step) && v > r.min && v < r.max) v = +(r.min + Math.round((v - r.min) / step) * step).toFixed(10);
    v = Math.max(r.min, Math.min(r.max, v));
    if (i) rangeSet(el, r.start, Math.max(v, r.start)); else rangeSet(el, Math.min(v, r.end), r.end);
  }
  doc.addEventListener('pointerdown', function (e) {
    var el = closest(e.target, '.rng'), take = null; if (!el || disabled(el)) return;
    var from = rangeOf(el);
    follow(el, e, function (x) {
      var v = x === 1 ? from.max : from.min + (from.max - from.min) * x, a = Math.abs(v - from.start), b = Math.abs(v - from.end);
      // The nearer end; when both are at one place the way it goes decides.
      if (take === null) take = a < b ? 0 : a > b ? 1 : v < from.start ? 0 : v > from.end ? 1 : from.start < from.end ? 0 : null;
      if (take === null) return;
      from.ends[take].focus(); rangePut(el, take, v);
    });
  });
  doc.addEventListener('keydown', function (e) {
    var th = closest(e.target, '.rng .th'), el = closest(th, '.rng'); if (!th || disabled(el)) return;
    var r = rangeOf(el), i = th === r.ends[1] ? 1 : 0, v = i ? r.end : r.start, one = +el.getAttribute('data-step') || 1, ten = Math.max(one, (r.max - r.min) / 10);
    var to = { ArrowLeft: v - one, ArrowDown: v - one, ArrowRight: v + one, ArrowUp: v + one, PageDown: v - ten, PageUp: v + ten, Home: r.min, End: r.max }[e.key];
    if (to === undefined) return;
    e.preventDefault(); rangePut(el, i, to);
  });
  window.vsRange = { set: rangeSet, get: function (el) { var r = rangeOf(el); return { start: r.start, end: r.end }; } };

  // ---- SizeField ----------------------------------------------------------------
  // .szf: the ratio is the one from before the typing, so rounding never adds up.
  function sizeOf(el) {
    var f = el.querySelectorAll('input');
    return { w: f[0], h: f[1], link: el.querySelector('button').getAttribute('aria-pressed') === 'true' };
  }
  // Match the desktop controls' nearest-even rounding at exactly half a pixel.
  function sizeRound(n) { var low = Math.floor(n); return n - low === 0.5 && low % 2 === 0 ? low : Math.round(n); }
  function sizeLimit(field) { var n = Math.floor(+field.max); return n >= 1 && Number.isFinite(n) ? n : 16384; }
  function sizeKeep(el) {
    var s = sizeOf(el);
    if (+s.w.value > 0 && +s.h.value > 0) {
      el.__ratio = s.h.value / s.w.value;
      s.w.__sizeLast = s.w.value; s.h.__sizeLast = s.h.value;
    }
  }
  each('szf', sizeKeep);
  doc.addEventListener('input', function (e) {
    var el = closest(e.target, '.szf'); if (!el) return;
    var s = sizeOf(el), field = e.target, wide = field === s.w, other = wide ? s.h : s.w;
    if (!wide && field !== s.h) return;
    var side = sizeRound(field.valueAsNumber); if (!Number.isFinite(side) || side < 1) return;
    side = Math.min(side, sizeLimit(field));
    if (s.link) {
      var ratio = el.__ratio || 1, limit = sizeLimit(other);
      if (!wide) ratio = 1 / ratio;
      if (side * ratio > limit) side = Math.max(1, sizeRound(limit / ratio));
      other.value = Math.max(1, Math.min(limit, sizeRound(side * ratio)));
      other.__sizeLast = other.value;
    }
    if (+field.value !== side) field.value = side;
    field.__sizeLast = field.value;
    if (!s.link) sizeKeep(el);
    tell(el, 'vs:size', { width: +s.w.value, height: +s.h.value });
  });
  doc.addEventListener('click', function (e) { var el = closest(e.target, '.szf'); if (el && closest(e.target, 'button')) sizeKeep(el); });
  // The rounded opposite side cannot always reconstruct the last accepted edit.
  doc.addEventListener('focusout', function (e) {
    var f = e.target; if (closest(f, '.szf input') && !(f.valueAsNumber >= 1)) f.value = f.__sizeLast || 1;
  });
  window.vsSize = { refresh: sizeKeep };

  // ---- ColorPicker --------------------------------------------------------------
  // .cp: a colour is kept as hue, strength and brightness, so that black and grey do not lose their hue.
  function hexRead(t) { t = t.trim().replace(/^#/, ''); if (/^[0-9a-f]{3}$/i.test(t)) t = t.replace(/./g, '$&$&'); return /^[0-9a-f]{6}$/i.test(t) ? '#' + t.toUpperCase() : null; }
  function hsvOf(hex, was) {
    var n = parseInt(hex.slice(1), 16), r = n >> 16, g = n >> 8 & 255, b = n & 255, max = Math.max(r, g, b), by = max - Math.min(r, g, b);
    if (!max) return { h: was.h, s: was.s, v: 0 };
    if (!by) return { h: was.h, s: 0, v: max / 255 };
    var h = ((max === r ? (g - b) / by : max === g ? 2 + (b - r) / by : 4 + (r - g) / by) * 60 + 360) % 360;
    return { h: !h && was.h === 360 ? 360 : h, s: by / max, v: max / 255 };
  }
  function hexOf(c) { return '#' + [5, 3, 1].map(function (n) { var k = (n + c.h / 60) % 6; return Math.round(255 * (c.v - c.v * c.s * Math.max(0, Math.min(1, k, 4 - k)))).toString(16).padStart(2, '0'); }).join('').toUpperCase(); }
  function colorShow(el, write) {
    var c = el.__hsv, hex = el.__hex, st = el.style, inp = el.querySelector('.iw input'), keep = el.querySelector('[data-keep]'), hue = el.querySelector('.cp-hue'), kept = false;
    st.setProperty('--hue', hexOf({ h: c.h, s: 1, v: 1 })); st.setProperty('--now', hex);
    st.setProperty('--x', c.s * 100 + '%'); st.setProperty('--y', (1 - c.v) * 100 + '%'); st.setProperty('--h', c.h / 3.6 + '%');
    if (hue.hasAttribute('role')) hue.setAttribute('aria-valuenow', Math.round(c.h));
    el.querySelectorAll('.cp-sw>*').forEach(function (b) { var on = hexRead(b.style.getPropertyValue('--c')) === hex; b.classList.toggle('on', on); kept = kept || on; });
    if (keep) { keep.setAttribute('aria-label', kept ? 'Remove this color' : 'Keep this color'); keep.innerHTML = kept ? icon('M4 12H20') : icon('M12 4V20M4 12H20'); }
    if (inp && (write || inp !== doc.activeElement || hexRead(inp.value) !== hex)) inp.value = hex;
  }
  function colorSet(el, hex, hsv, write) {
    var was = el.__hex; el.__hsv = hsv || (hex === was ? el.__hsv : hsvOf(hex, el.__hsv)); el.__hex = hex; colorShow(el, write);
    if (hex !== was) tell(el, 'vs:color', { hex: hex });
  }
  function colorPick(el, to) { var c = Object.assign({}, el.__hsv, to); colorSet(el, hexOf(c), c); }
  each('cp', function (el) {
    var inp = el.querySelector('.iw input'); el.__hex = inp && hexRead(inp.value) || '#A11F31'; el.__hsv = hsvOf(el.__hex, { h: 0, s: 0, v: 0 }); colorShow(el, true);
    el.addEventListener('pointerdown', function (e) {
      var sq = closest(e.target, '.cp-sq'), hue = closest(e.target, '.cp-hue');
      if (sq) follow(sq, e, function (x, y) { colorPick(el, { s: x, v: 1 - y }); });
      if (hue) follow(hue, e, function (x) { colorPick(el, { h: x * 360 }); });
    });
    el.addEventListener('keydown', function (e) {
      var c = el.__hsv, far = e.shiftKey ? 10 : 1, x = { ArrowLeft: -far, ArrowRight: far }[e.key] || 0, y = { ArrowDown: -far, ArrowUp: far }[e.key] || 0, lim = function (v, m) { return Math.max(0, Math.min(m, v)); };
      if (e.key === 'Enter' && e.target === inp && hexRead(inp.value)) { colorSet(el, hexRead(inp.value), null, true); return; }
      if (!x && !y) return;
      if (closest(e.target, '.cp-sq')) colorPick(el, { s: lim(c.s + x / 100, 1), v: lim(c.v + y / 100, 1) });
      else if (closest(e.target, '.cp-hue')) colorPick(el, { h: lim(c.h + x + y, 360) });
      else return;
      e.preventDefault();
    });
    el.addEventListener('input', function (e) { if (e.target === inp && inp.value.replace('#', '').length === 6 && hexRead(inp.value)) colorSet(el, hexRead(inp.value)); });
    if (inp) inp.addEventListener('blur', function () { colorSet(el, hexRead(inp.value) || el.__hex, null, true); });
    el.addEventListener('click', function (e) {
      var sw = closest(e.target, '.cp-sw>*'), box = el.querySelector('.cp-sw'), b;
      if (sw) colorSet(el, hexRead(sw.style.getPropertyValue('--c')) || el.__hex);
      if (!closest(e.target, '[data-keep]') || !box) return;
      if ((b = box.querySelector('.on'))) b.remove();
      else { b = make('button'); b.type = 'button'; b.style.setProperty('--c', el.__hex); b.setAttribute('aria-label', el.__hex); box.append(b); }
      colorShow(el); tell(el, 'vs:colors', { colors: Array.prototype.map.call(box.children, function (s) { return hexRead(s.style.getPropertyValue('--c')); }) });
    });
  });
  window.vsColor = { set: function (el, hex) { if (hexRead(hex)) colorSet(el, hexRead(hex)); }, get: function (el) { return el.__hex; } };

  // ---- TreeView -----------------------------------------------------------------
  // .tree: its .tr are flat, and how deep each one is says what is in what.
  function treeDepth(tr) { return +tr.getAttribute('aria-level') || (+tr.style.getPropertyValue('--d') || 0) + 1; }
  function treeRows(tree) { return Array.prototype.slice.call(tree.querySelectorAll('.tr')); }
  // The rows that are in this one.
  function treeInside(tr) { var out = [], n = tr, d = treeDepth(tr); while ((n = n.nextElementSibling)) { if (!n.matches('.tr')) continue; if (treeDepth(n) <= d) break; out.push(n); } return out; }
  function treeUp(tr) { var n = tr, d = treeDepth(tr); while ((n = n.previousElementSibling)) if (n.matches('.tr') && treeDepth(n) < d) return n; return null; }
  function treeShow(tree) {
    var shut = 0;
    treeRows(tree).forEach(function (tr) {
      var d = treeDepth(tr), open = tr.getAttribute('aria-expanded'), cv = tr.querySelector('.cv path');
      if (shut && d <= shut) shut = 0;
      tr.hidden = !!shut; if (!shut && open === 'false') shut = d;
      if (cv && open) cv.setAttribute('d', open === 'true' ? 'M6 9L12 15L18 9' : 'M9 6L15 12L9 18');
    });
  }
  function treeOpen(tree, tr, open) { if (!tr.hasAttribute('aria-expanded') || tr.getAttribute('aria-expanded') === String(open)) return; tr.setAttribute('aria-expanded', open); treeShow(tree); tell(tree, 'vs:toggle', { item: tr, open: open }); }
  function treeSelect(tree, tr) {
    treeRows(tree).forEach(function (r) { var on = r === tr; r.classList.toggle('is-sel', on); r.setAttribute('aria-selected', on); r.tabIndex = on ? 0 : -1; });
    tr.focus(); tell(tree, 'vs:select', { item: tr });
  }
  each('tree', function (tree) {
    var rows = treeRows(tree), at = tree.querySelector('.is-sel') || rows[0];
    if (!tree.hasAttribute('role')) tree.setAttribute('role', 'tree');
    rows.forEach(function (tr) {
      tr.setAttribute('role', 'treeitem'); tr.setAttribute('aria-level', treeDepth(tr)); tr.tabIndex = tr === at ? 0 : -1;
      if (tr.querySelector('.cv') && !tr.hasAttribute('aria-expanded')) tr.setAttribute('aria-expanded', treeInside(tr).length > 0);
    });
    treeShow(tree);
    tree.addEventListener('click', function (e) {
      var tr = closest(e.target, '.tr'); if (!tr) return;
      if (closest(e.target, '.cv')) treeOpen(tree, tr, tr.getAttribute('aria-expanded') !== 'true'); else treeSelect(tree, tr);
    });
    tree.addEventListener('dblclick', function (e) { var tr = closest(e.target, '.tr'); if (tr && !closest(e.target, '.cv')) treeOpen(tree, tr, tr.getAttribute('aria-expanded') !== 'true'); });
    tree.addEventListener('keydown', function (e) {
      var tr = closest(e.target, '.tr'); if (!tr || e.altKey || e.ctrlKey || e.metaKey) return;
      var seen = treeRows(tree).filter(function (r) { return !r.hidden; }), i = seen.indexOf(tr), open = tr.getAttribute('aria-expanded'), to;
      if (e.key === 'ArrowDown') to = seen[i + 1]; else if (e.key === 'ArrowUp') to = seen[i - 1];
      else if (e.key === 'Home') to = seen[0]; else if (e.key === 'End') to = seen[seen.length - 1];
      else if (e.key === 'ArrowRight') { if (open === 'false') treeOpen(tree, tr, true); else if (open) to = treeInside(tr)[0]; }
      else if (e.key === 'ArrowLeft') { if (open === 'true') treeOpen(tree, tr, false); else to = treeUp(tr); }
      else return;
      e.preventDefault(); if (to) treeSelect(tree, to);
    });
  });

  // ---- SplitPane ----------------------------------------------------------------
  function splitSet(el, at) {
    var hd = el.querySelector('.hd'); at = Math.max(0, Math.min(100, at));
    el.style.gridTemplateColumns = 'minmax(0,' + at + 'fr) 7px minmax(0,' + (100 - at) + 'fr)'; hd.setAttribute('aria-valuenow', Math.round(at));
    tell(el, 'vs:split', { at: at });
  }
  function splitAt(el) { var w = el.clientWidth - 7; return w > 0 ? el.firstElementChild.getBoundingClientRect().width / w * 100 : +el.querySelector('.hd').getAttribute('aria-valuenow') || 0; }
  each('spl', function (el) {
    var hd = el.querySelector('.hd'); if (!hd) return;
    hd.setAttribute('role', 'separator'); if (!hd.hasAttribute('tabindex')) hd.tabIndex = 0;
    hd.addEventListener('pointerdown', function (e) {
      if (e.button) return;
      var by = e.clientX - hd.getBoundingClientRect().left;
      hd.classList.add('on'); hd.focus();
      function end(ev) { if (ev.pointerId !== e.pointerId) return; hd.classList.remove('on'); doc.removeEventListener('pointerup', end); doc.removeEventListener('pointercancel', end); }
      doc.addEventListener('pointerup', end); doc.addEventListener('pointercancel', end);
      follow(el, e, function (x) { var w = el.clientWidth; splitSet(el, (x * w - by) / (w - 7) * 100); });
    });
    hd.addEventListener('keydown', function (e) {
      var step = 1600 / Math.max(160, el.clientWidth - 7), to = { ArrowLeft: splitAt(el) - step, ArrowRight: splitAt(el) + step, Home: 0, End: 100 }[e.key];
      if (to === undefined) return; e.preventDefault(); splitSet(el, to);
    });
  });
  window.vsSplit = { set: splitSet, get: splitAt };

  // ---- Reorder ------------------------------------------------------------------
  // [data-reorder]: its rows move by a drag or with Alt and an arrow key, and vs:move says so.
  function orderRow(list, t) { while (t && t.parentElement !== list) t = t.parentElement; return t; }
  // The rows that this one can change places with, itself included. In a tree those are in the same parent.
  function orderRows(list, row) {
    var all = Array.prototype.filter.call(list.children, function (r) { return !r.hidden && !r.matches('.ro-line'); });
    if (!list.matches('.tree')) return all;
    var up = treeUp(row), d = treeDepth(row);
    return all.filter(function (r) { return treeDepth(r) === d && treeUp(r) === up; });
  }
  function orderEnd(list, row) { var inside = list.matches('.tree') ? treeInside(row).filter(function (r) { return !r.hidden; }) : []; return inside.pop() || row; }
  function orderCan(list, row) {
    var table = closest(list, 'table');
    return !row.hasAttribute('data-fixed') && !disabled(row) && !(table && table.querySelector('th[aria-sort]:not([aria-sort=none])')) && orderRows(list, row).length > 1;
  }
  function orderMove(list, row, to) {
    var rows = orderRows(list, row), from = rows.indexOf(row), tree = list.matches('.tree'), at = doc.activeElement; if (to === from || !rows[to]) return;
    var e = new CustomEvent('vs:move', { bubbles: true, cancelable: true, detail: { item: row, parent: tree ? treeUp(row) : null, from: from, to: to } });
    if (!list.dispatchEvent(e)) return;
    var block = tree ? [row].concat(treeInside(row)) : [row], other = rows[to], end = tree && to > from ? treeInside(other).pop() || other : other;
    if (to > from) end.after.apply(end, block); else other.before.apply(other, block);
    if (row.contains(at)) at.focus();
  }
  doc.addEventListener('pointerdown', function (e) {
    var list = closest(e.target, '[data-reorder]'), row = list && orderRow(list, e.target); if (!row || e.button || e.ctrlKey || e.metaKey || e.shiftKey) return;
    var grip = closest(e.target, '[data-grip]');
    // A press on a button or a field in the row is meant for it. A finger without a grip scrolls.
    if (!grip && (e.pointerType === 'touch' || row.querySelector('[data-grip]') || closest(e.target, 'a,button,input,select,textarea,label,.cv')) || !orderCan(list, row)) return;
    var x = e.clientX, y = e.clientY, line = null, to = -1, timer = 0, view = list;
    while (view && !(view.scrollHeight > view.clientHeight && /auto|scroll/.test(getComputedStyle(view).overflowY))) view = view.parentElement;
    function box() { return list.getBoundingClientRect(); }
    function aim() {
      var rows = orderRows(list, row), from = rows.indexOf(row), gap = 0, b = box();
      while (gap < rows.length) { var r = rows[gap].getBoundingClientRect(); if (y < r.top + r.height / 2) break; gap++; }
      to = gap > from ? gap - 1 : gap;
      var top = gap < rows.length ? rows[gap].getBoundingClientRect().top : orderEnd(list, rows[gap - 1]).getBoundingClientRect().bottom;
      var left = list.matches('.tree') ? parseFloat(getComputedStyle(row).paddingLeft) || 0 : 0;
      line.style.cssText = 'left:' + (b.left + left) + 'px;top:' + (top - 1) + 'px;width:' + (b.width - left) + 'px';
    }
    // Near an edge it scrolls on by itself.
    function scroll() { if (!view) return; var b = view.getBoundingClientRect(), way = y < b.top + 24 ? -1 : y > b.bottom - 24 ? 1 : 0; if (way) { view.scrollTop += way * 8; aim(); } }
    function move(ev) {
      if (ev.pointerId !== e.pointerId) return;
      if (!line && Math.abs(ev.clientX - x) < 4 && Math.abs(ev.clientY - y) < 4) return;
      x = ev.clientX; y = ev.clientY;
      if (!line) { line = make('i', 'ro-line'); (closest(list, 'dialog') || doc.body).append(line); doc.documentElement.classList.add('ro-drag'); timer = setInterval(scroll, 30); }
      ev.preventDefault(); aim();
    }
    function stop(drop) {
      clearInterval(timer); doc.removeEventListener('pointermove', move); doc.removeEventListener('pointerup', up); doc.removeEventListener('pointercancel', up); doc.removeEventListener('keydown', esc, true);
      if (!line) return;
      line.remove(); doc.documentElement.classList.remove('ro-drag');
      // The click that comes after a drag is not one.
      var no = function (ev) { ev.preventDefault(); ev.stopPropagation(); }; doc.addEventListener('click', no, true); setTimeout(function () { doc.removeEventListener('click', no, true); });
      if (drop && to >= 0) orderMove(list, row, to);
    }
    function up(ev) { if (ev.pointerId !== e.pointerId) return; var b = box(); stop(ev.type === 'pointerup' && ev.clientX >= b.left && ev.clientX <= b.right && ev.clientY >= b.top && ev.clientY <= b.bottom); }
    function esc(ev) { if (ev.key === 'Escape' && line) { ev.preventDefault(); ev.stopPropagation(); stop(false); } }
    if (grip) e.preventDefault();
    if (grip) grip.focus();
    doc.addEventListener('pointermove', move); doc.addEventListener('pointerup', up); doc.addEventListener('pointercancel', up); doc.addEventListener('keydown', esc, true);
  });
  doc.addEventListener('keydown', function (e) {
    var by = !e.altKey || e.ctrlKey || e.metaKey ? 0 : e.key === 'ArrowUp' ? -1 : e.key === 'ArrowDown' ? 1 : 0, list = by && closest(e.target, '[data-reorder]'), row = list && orderRow(list, e.target);
    if (!row) return;
    e.preventDefault(); if (orderCan(list, row)) orderMove(list, row, orderRows(list, row).indexOf(row) + by);
  });

  // ---- Gallery ------------------------------------------------------------------
  // Galleries select one item by default. A multiselect listbox moves focus without
  // discarding other choices; its host owns item identities and the export plan.
  each('gal', function (el) {
    var tiles = function () { return Array.from(el.children).filter(function (t) { return t.classList.contains('gal-t'); }); };
    var available = function (t) { return !t.hidden && !t.hasAttribute('disabled') && t.getAttribute('aria-disabled') !== 'true'; };
    var multiple = function () { return el.getAttribute('aria-multiselectable') === 'true'; };
    function tabStop(all, at) {
      var visible = all.filter(available);
      if (!at || !visible.includes(at)) at = visible.find(function (t) { return t.tabIndex === 0; }) ||
        visible.find(function (t) { return t.getAttribute('aria-selected') === 'true'; }) || visible[0];
      all.forEach(function (t) { var stop = t === at ? 0 : -1; if (t.tabIndex !== stop) t.tabIndex = stop; });
    }
    function move(tile, choose) {
      var all = tiles();
      if (!all.includes(tile) || !available(tile)) return;
      tabStop(all, tile);
      if (choose) {
        if (multiple()) tile.setAttribute('aria-selected', tile.getAttribute('aria-selected') !== 'true');
        else all.forEach(function (t) { t.setAttribute('aria-selected', t === tile); });
      }
      tile.focus();
      if (choose) tell(el, 'vs:select', { item: tile });
    }
    tabStop(tiles());
    new MutationObserver(function () { tabStop(tiles()); }).observe(el, {
      childList: true, subtree: true, attributes: true, attributeFilter: ['hidden', 'aria-disabled', 'disabled']
    });
    el.addEventListener('click', function (e) { var t = closest(e.target, '.gal-t'); if (t) move(t, true); });
    el.addEventListener('dblclick', function (e) { var t = closest(e.target, '.gal-t'); if (t && t.parentElement === el && available(t)) tell(el, 'vs:open', { item: t }); });
    el.addEventListener('keydown', function (e) {
      var t = closest(e.target, '.gal-t');
      if (!t || t !== e.target || t.parentElement !== el || !available(t) || e.ctrlKey || e.metaKey || e.altKey) return;
      if (e.key === 'Enter') { e.preventDefault(); tell(el, 'vs:open', { item: t }); return; }
      if (!['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End', ' '].includes(e.key)) return;
      e.preventDefault();
      var grid = tiles().filter(function (item) { return !item.hidden; }), target;
      if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
        // Disabled tiles occupy a column; filtered tiles do not. Choose the nearest
        // available column on the next available row, including a short last row.
        var wide = 1, i = grid.indexOf(t), step = e.key === 'ArrowUp' ? -1 : 1;
        while (wide < grid.length && grid[wide].offsetTop === grid[0].offsetTop) wide++;
        for (var row = Math.floor(i / wide) + step; !target && row >= 0 && row * wide < grid.length; row += step) {
          var best = Infinity;
          grid.slice(row * wide, (row + 1) * wide).forEach(function (item, col) {
            var distance = Math.abs(col - i % wide);
            if (available(item) && distance < best) { target = item; best = distance; }
          });
        }
      } else {
        var all = grid.filter(available), at = all.indexOf(t);
        target = all[{ ArrowLeft: at - 1, ArrowRight: at + 1, Home: 0, End: all.length - 1, ' ': at }[e.key]];
      }
      if (target) move(target, e.key === ' ' || !multiple());
    });
  });

  // ---- ViewFrame ----------------------------------------------------------------
  // .vwf: the angles that a 3D model is seen from. What draws it listens to vs:camera or uses the custom properties.
  function camSet(el, to) {
    var was = el.__cam, c = Object.assign({}, was, to), lim = function (v, a, b) { return Math.max(a, Math.min(b, v)); };
    c.yaw = (c.yaw % 360 + 360) % 360; c.pitch = lim(c.pitch, -89, 89); c.zoom = lim(c.zoom, +el.getAttribute('data-min') || 0.25, +el.getAttribute('data-max') || 8);
    // Half of the model can leave the view, more would lose it.
    var far = 0.5 * Math.max(1, c.zoom); c.x = lim(c.x, -far, far); c.y = lim(c.y, -far, far);
    if (el.__shown && ['yaw', 'pitch', 'zoom', 'x', 'y'].every(function (k) { return c[k] === was[k]; })) return;
    el.__cam = c; el.__shown = true; for (var k in c) el.style.setProperty('--' + k, c[k]);
    tell(el, 'vs:camera', Object.assign({}, c));
  }
  // Larger or smaller, and what is at a point stays there. The point is in heights of the view from its middle.
  function camZoom(el, by, x, y) {
    var c = el.__cam, zoom = Math.max(+el.getAttribute('data-min') || 0.25, Math.min(+el.getAttribute('data-max') || 8, c.zoom * by)), real = zoom / c.zoom;
    camSet(el, { zoom: zoom, x: x - (x - c.x) * real, y: y - (y - c.y) * real });
  }
  function camTurn(el, on) {
    var b = el.querySelector('[data-view=turn]'); on = on && !still.matches; if (b) { b.setAttribute('aria-pressed', on); b.classList.toggle('on', on); }
    if (on === !!el.__turn) return;
    if (!on) { cancelAnimationFrame(el.__turn); el.__turn = 0; return; }
    var last = 0;
    // Frames stop by themselves in a hidden tab. A hidden view stands still.
    el.__turn = requestAnimationFrame(function go(now) {
      if (!el.isConnected || still.matches) { camTurn(el, false); return; }
      if (last && !el.__held && el.getClientRects().length) camSet(el, { yaw: el.__cam.yaw + (+el.getAttribute('data-speed') || 30) * Math.min(1, (now - last) / 1000) });
      last = now; el.__turn = requestAnimationFrame(go);
    });
  }
  function camLook(el, name) {
    var to = { front: [0, 0], back: [180, 0], side: [90, 0], top: [0, 89] }[name];
    camTurn(el, false); camSet(el, to ? { yaw: to[0], pitch: to[1] } : el.__home);
  }
  each('vwf', function (el) {
    var v = el.querySelector('.vwf-v'); if (!v) return;
    el.__home = { yaw: +el.getAttribute('data-yaw') || 0, pitch: +el.getAttribute('data-pitch') || 0, zoom: +el.getAttribute('data-zoom') || 1, x: 0, y: 0 }; el.__cam = el.__home; camSet(el, {});
    if (el.hasAttribute('data-turning')) camTurn(el, true);
    v.addEventListener('dblclick', function () { camLook(el, 'reset'); });
    v.addEventListener('contextmenu', function (e) { e.preventDefault(); });
    v.addEventListener('pointerdown', function (e) {
      if (el.__held) return;
      var x = e.clientX, y = e.clientY, moves = e.button > 0 || e.shiftKey; e.preventDefault(); v.focus(); el.__held = true;
      function move(ev) {
        if (ev.pointerId !== e.pointerId) return;
        var dx = ev.clientX - x, dy = ev.clientY - y, tall = v.clientHeight || 1, c = el.__cam; x = ev.clientX; y = ev.clientY;
        camSet(el, moves ? { x: c.x + dx / tall, y: c.y + dy / tall } : { yaw: c.yaw - dx * 0.45, pitch: c.pitch + dy * 0.45 });
      }
      function up(ev) { if (ev.pointerId !== e.pointerId) return; el.__held = false; doc.removeEventListener('pointermove', move); doc.removeEventListener('pointerup', up); doc.removeEventListener('pointercancel', up); }
      doc.addEventListener('pointermove', move); doc.addEventListener('pointerup', up); doc.addEventListener('pointercancel', up);
    });
    v.addEventListener('wheel', function (e) {
      if (!e.deltaY) return; e.preventDefault(); var r = v.getBoundingClientRect(), tall = r.height || 1;
      camZoom(el, Math.pow(1.1, -e.deltaY / (e.deltaMode ? 3 : 100)), (e.clientX - r.left - r.width / 2) / tall, (e.clientY - r.top - r.height / 2) / tall);
    }, { passive: false });
    v.addEventListener('keydown', function (e) {
      var c = el.__cam, x = { ArrowLeft: -1, ArrowRight: 1 }[e.key] || 0, y = { ArrowUp: 1, ArrowDown: -1 }[e.key] || 0; if (e.ctrlKey || e.metaKey || e.altKey) return;
      if (x || y) camSet(el, e.shiftKey ? { x: c.x + x * 0.05, y: c.y - y * 0.05 } : { yaw: c.yaw + x * 15, pitch: c.pitch + y * 15 });
      else if (e.key === '+' || e.key === '=') camZoom(el, 1.1, 0, 0); else if (e.key === '-') camZoom(el, 1 / 1.1, 0, 0);
      else if (e.key === 'Home') camLook(el, 'reset'); else return;
      e.preventDefault();
    });
  });
  // After the click has pressed the button of the turntable.
  doc.addEventListener('click', function (e) { var b = closest(e.target, '[data-view]'), el = closest(b, '.vwf'), name = b && b.getAttribute('data-view'); if (!el) return; if (name === 'turn') camTurn(el, b.getAttribute('aria-pressed') === 'true'); else camLook(el, name); });
  window.vsView = { set: camSet, get: function (el) { return Object.assign({}, el.__cam); }, turn: camTurn };

  // ---- PackageCard --------------------------------------------------------------
  // .pkc: an icon for each part, and with data-lines pages of them that follow the width.
  function pkgShow(el, page) {
    var list = el.querySelector('.pkc-p'), all = Array.prototype.slice.call(list.children), lines = +el.getAttribute('data-lines') || 0, g = el.querySelector('.pkc-g');
    var size = lines * (getComputedStyle(list).gridTemplateColumns.split(' ').length || 1) || all.length || 1, pages = Math.max(1, Math.ceil(all.length / size));
    page = el.__page = Math.max(0, Math.min(pages - 1, page));
    all.forEach(function (li, i) { li.hidden = i < page * size || i >= (page + 1) * size; });
    // The last page keeps the height of a full one, so that nothing below it moves.
    list.style.minHeight = pages > 1 ? lines * 28 + 16 + 'px' : ''; list.style.alignContent = 'start'; list.style.boxSizing = 'border-box';
    if (!g && pages > 1) {
      g = make('span', 'pkc-g'); g.innerHTML = '<button class="ib2" type="button" aria-label="Previous parts">' + icon('M15 6L9 12L15 18') + '</button><i></i><button class="ib2" type="button" aria-label="More parts">' + icon('M9 6L15 12L9 18') + '</button>';
      el.querySelector('.pkc-h b').after(g);
      g.firstChild.addEventListener('click', function () { pkgShow(el, el.__page - 1); }); g.lastChild.addEventListener('click', function () { pkgShow(el, el.__page + 1); });
    }
    if (g) { g.hidden = pages < 2; g.querySelector('i').textContent = page + 1 + ' / ' + pages; g.firstChild.disabled = !page; g.lastChild.disabled = page === pages - 1; }
  }
  each('pkc', function (el) {
    var list = el.querySelector('.pkc-p'); if (!list) return;
    function fill() {
      Array.prototype.forEach.call(list.children, function (li) {
        var name = (li.querySelector('span') || li).textContent; if (li.querySelector('svg')) return;
        if (/\/$/.test(name)) li.insertAdjacentHTML('afterbegin', DIR); else if (extOf(name)) li.insertAdjacentHTML('afterbegin', fileIcon(name, true));
        li.title = li.title || name;
      });
      pkgShow(el, el.__page || 0);
    }
    fill(); new MutationObserver(fill).observe(list, { childList: true });
    if (window.ResizeObserver) new ResizeObserver(function () { pkgShow(el, el.__page); }).observe(el);
  });

  // ---- CompareView --------------------------------------------------------------
  // .cmpv: the rows go by the second set, and what is gone stands after the row that it followed.
  function comparePairs(set) { return (Array.isArray(set) ? set : Object.keys(set || {}).map(function (k) { return [k, set[k]]; })).map(function (p) { return [String(p[0]), p[1] == null ? '' : String(p[1])]; }); }
  function compareSets(before, after) {
    var old = comparePairs(before), open = new Map(), gone = {}, last = -1, all = [];
    old.forEach(function (p, i) { if (!open.has(p[0])) open.set(p[0], []); open.get(p[0]).push(i); });
    var rows = comparePairs(after).map(function (p) { var q = open.get(p[0]), at = q && q.length ? q.shift() : -1; return { name: p[0], before: at < 0 ? null : old[at][1], after: p[1], change: at < 0 ? 'add' : old[at][1] === p[1] ? '' : 'chg', at: at }; });
    var kept = new Set(rows.map(function (r) { return r.at; }));
    old.forEach(function (p, i) { if (kept.has(i)) last = i; else (gone[last] = gone[last] || []).push({ name: p[0], before: p[1], after: null, change: 'del' }); });
    all = gone[-1] || [];
    rows.forEach(function (r) { all.push(r); if (r.at >= 0 && gone[r.at]) all = all.concat(gone[r.at]); });
    return all;
  }
  function compareCount(el) {
    var parts = [['chg', 'changed'], ['add', 'added'], ['del', 'removed']].map(function (k) { return [el.querySelectorAll('tbody .' + k[0]).length, k[1]]; }).filter(function (p) { return p[0]; });
    var s = el.querySelector('[role=status]'); if (s) s.textContent = parts.length ? parts.map(function (p) { return p.join(' '); }).join(', ') : 'No differences';
  }
  window.vsCompare = {
    of: compareSets,
    show: function (el, before, after) {
      el.querySelector('tbody').replaceChildren.apply(el.querySelector('tbody'), compareSets(before, after).map(function (r) {
        var tr = make('tr', r.change); tr.append(make('td', '', { add: '+', del: '\u2212', chg: '~' }[r.change] || ''), make('th', '', r.name), make('td', '', r.before || ''), make('td', '', r.after || '')); if (!r.change) tr.removeAttribute('class'); return tr;
      }));
      compareCount(el);
    }
  };
  each('cmpv', compareCount);
  // After the click has turned the switch.
  doc.addEventListener('click', function (e) { var el = closest(e.target, '.cmpv-h .ch') && closest(e.target, '.cmpv'); if (el) el.classList.toggle('only', el.querySelector('[role=switch]').getAttribute('aria-checked') === 'true'); });
  doc.addEventListener('keyup', function (e) { var el = closest(e.target, '.cmpv-h [role=switch]') && closest(e.target, '.cmpv'); if (el) el.classList.toggle('only', e.target.getAttribute('aria-checked') === 'true'); });

  // ---- TipPanel -----------------------------------------------------------------
  function tipOf(el) {
    var own = el.elements.own, text = own ? own.value.trim().replace(',', '.') : '', on = el.querySelector('.amt [aria-pressed=true]'), least = +el.getAttribute('data-min') || 1, most = +el.getAttribute('data-max') || 500;
    var amount = text ? (/^\d*\.?\d{0,2}$/.test(text) ? +text : 0) : on ? +on.value : 0;
    return { amount: amount > 0 && amount >= least && amount <= most ? amount : 0, wrong: !!text, least: least, most: most };
  }
  function tipText(el, n) { return (el.getAttribute('data-format') || '$0').replace('0', function () { return n % 1 ? n.toFixed(2) : String(n); }); }
  function tipShow(el) {
    var t = tipOf(el), send = el.querySelector('[type=submit]'), own = el.elements.own, err = el.querySelector('.f-err'), bad = t.wrong && !t.amount;
    send.disabled = !t.amount || el.getAttribute('aria-busy') === 'true'; send.textContent = t.amount ? 'Tip ' + tipText(el, t.amount) : 'Tip';
    if (!own) return;
    own.setAttribute('aria-invalid', bad);
    if (bad && !err) { err = make('span', 'f-err'); err.setAttribute('role', 'alert'); closest(own, '.fld').append(err); }
    if (err) { err.hidden = !bad; err.textContent = bad ? 'From ' + tipText(el, t.least) + ' to ' + tipText(el, t.most) + '.' : ''; }
  }
  each('tipp', function (el) {
    var own = el.elements.own;
    function press(on) { el.querySelectorAll('.amt button').forEach(function (b) { b.setAttribute('aria-pressed', b === on); b.classList.remove('on'); }); }
    if (own && own.value) press(null);
    el.addEventListener('input', function (e) { if (e.target === own && own.value.trim()) press(null); tipShow(el); });
    el.addEventListener('submit', function (e) { e.preventDefault(); var t = tipOf(el), m = el.elements.message; if (t.amount && el.getAttribute('aria-busy') !== 'true') tell(el, 'vs:tip', { amount: t.amount, message: m && m.value.trim() || null }); });
    new MutationObserver(function () { tipShow(el); }).observe(el, { attributes: true, attributeFilter: ['aria-busy', 'data-min', 'data-max', 'data-format'] });
    tipShow(el);
  });
  // After the click has pressed the amount.
  doc.addEventListener('click', function (e) { var b = closest(e.target, '.tipp .amt button'), el = closest(b, '.tipp'); if (!el) return; if (el.elements.own) el.elements.own.value = ''; tipShow(el); });

  // ---- LockedContent ------------------------------------------------------------
  function lockSet(el, on) { el.classList.toggle('is-locked', on); el.querySelector('.lckd-c').inert = on; if (on && el.querySelector('.lckd-c').contains(doc.activeElement)) doc.activeElement.blur(); }
  each('lckd', function (el) { lockSet(el, el.classList.contains('is-locked')); });
  window.vsLock = { set: lockSet };

  // ---- Windows by their size (components/WindowChrome, components/ChromeParts) ----
  // Below 560 px a window takes its small form, .is-small; data-vw-small on it keeps that at any width, and data-vw-small="off" keeps the full one.
  // A bar with a More key (.vc-more) keeps what fits in its own width. First its pages lose their names, then the
  // parts below go, in this order, and what they do moves into the menu of the More key. At last the name goes.
  var VW_GIVE = ['.vc-mid .vc-s', '.idx', '.ib2[aria-label=Account]', '.lmeter', '.vc-menu', '.vc-mw:has(>[data-act=snap])', '[data-act=full]', '[data-act=fold]', '.vc-mw:has(>[aria-label$="other windows"])', '[data-vw-panel]', '[aria-label="Open files"]',
    '.srch', '.bc', '.vc-lock', '.ib2[aria-label^=Alerts]', '.vc-mw:has(>.ib2[aria-label="App menu"])', '.ib2[aria-label=Search]', '[data-act=pin]', '[aria-label=History]', '[aria-label=Pages]',
    ':is(.vc,.vc-start,.vc-end)>:not(.vc-drag,.vc-ctl,.vc-start,.vc-end,.vc-more,.vc-nm,.vc-t,.vc-mid,.vc-on,.bgroup,:has(.vc-app))']; // and last, what is no part of the kit
  function vwFit(bar) {
    var more = bar.querySelector('.vc-more');
    if (!bar.clientWidth || bar.querySelector(VW_OPEN) || (doc.activeElement && doc.activeElement.matches('.srch input') && bar.contains(doc.activeElement))) return;
    (bar.__gone || []).forEach(function (el) { el.hidden = false; });
    bar.__gone = []; more.hidden = !vwAway(bar).length; bar.classList.remove('is-tight', 'is-slim');
    function over() { return bar.scrollWidth > bar.clientWidth + 1; }
    if (over()) bar.classList.add('is-tight');
    for (var i = 0; i < VW_GIVE.length && over(); i++) bar.querySelectorAll(VW_GIVE[i]).forEach(function (el) {
      // A part that stands elsewhere in the small form, such as the pages of Bench at the foot, takes no room here.
      if (el.hidden || closest(el, '.vc-more') || closest(el.parentElement, '[hidden]') || getComputedStyle(el).position === 'absolute') return;
      el.hidden = true; bar.__gone.push(el);
      if (el.matches('button,.vc-mw,.srch') || el.querySelector('button')) more.hidden = false;
    });
    if (over()) bar.classList.add('is-slim'); // the smallest windows keep their keys and lose the name
  }
  // One line for each thing the hidden parts can do. It presses the hidden key.
  // The pages and files of a side panel that a small window has no room for.
  function vwAway(bar) {
    var win = closest(bar, '.vw');
    if (!win || win.classList.contains('is-min') || win.classList.contains('no-side') && !win.classList.contains('is-small')) return [];
    return Array.prototype.filter.call(win.querySelectorAll('.vw-side :is(button,a)'), function (b) {
      return !closest(b, '.vc') && !b.getClientRects().length && !/^Close /.test(b.getAttribute('aria-label') || '');
    });
  }
  function vwMore(more) {
    var menu = more.querySelector('.mnu'), bar = closest(more, '.vc,.tbar'); menu.textContent = '';
    vwAway(bar).concat(bar.__gone || []).forEach(function (el) {
      var own = el.matches('.vc-mw') ? el.querySelectorAll('.mnu [role=menuitem]') : el.matches('button,a,.srch') ? [el] : el.querySelectorAll('button');
      Array.prototype.forEach.call(own, function (b, i) {
        if (disabled(b) || closest(b, '.vc-snap') && i > 1) return;
        var line = make('div', 'mi'), icon = b.querySelector('svg'), name = b.matches('.srch') ? b.querySelector('input').getAttribute('aria-label') : b.getAttribute('aria-label') || b.matches('a') && b.title || (b.querySelector(b.getAttribute('aria-pressed') === 'true' ? '.vc-g-alt+span' : '.vc-g-rest+span') || b).textContent.trim();
        if (icon) { icon = icon.cloneNode(true); icon.setAttribute('class', 'i'); if (icon.getAttribute('viewBox') === '0 0 12 12') icon.setAttribute('stroke-width', '1'); line.append(icon); }
        line.append(name); line.setAttribute('role', 'menuitem'); line.tabIndex = -1;
        line.addEventListener('click', function (e) {
          e.stopPropagation(); vwOpen(more.firstElementChild, false);
          if (b.matches('.srch')) { el.hidden = false; b.querySelector('input').focus(); } else b.click();
          vwFit(bar);
        });
        menu.append(line);
      });
    });
  }
  each('vc-more', function (more) {
    var bar = closest(more, '.vc,.tbar'); if (!bar) return;
    vwSize(closest(bar, '.vw')); vwFit(bar);
    if (window.ResizeObserver) new ResizeObserver(function () { vwFit(bar); }).observe(bar);
    if (doc.fonts && doc.fonts.ready) doc.fonts.ready.then(function () { vwFit(bar); });
    bar.addEventListener('focusout', function (e) { if (e.target.matches('.srch input')) setTimeout(function () { vwFit(bar); }); });
  });
  function vwSize(win) {
    if (!win || !win.clientWidth || !/ vw--(lines|bench|tray|chamber|rack|section|slide)\b/.test(' ' + win.className)) return;
    var keep = win.getAttribute('data-vw-small'), small = keep === null ? win.clientWidth < 560 : keep !== 'off';
    if (win.classList.contains('is-small') === small) return;
    win.classList.toggle('is-small', small);
    win.querySelectorAll('.vc-more').forEach(function (more) { vwFit(closest(more, '.vc,.tbar')); });
  }
  each('vw', function (win) {
    vwSize(win);
    if (window.ResizeObserver) new ResizeObserver(function () { vwSize(win); }).observe(win);
    // The heading of Section folds into the top line when its page scrolls.
    if (win.classList.contains('vw--section')) win.addEventListener('scroll', function (e) {
      var body = e.target, down = win.classList.contains('is-scrolled');
      if (!body.matches('.vw-body')) return;
      // Folded it gives the page its own height, so there has to be more than that to scroll.
      var head = win.querySelector('.vw-head'), room = body.scrollHeight - body.clientHeight;
      if (!down && body.scrollTop > 8 && room > head.offsetHeight + 16) win.classList.add('is-scrolled');
      else if (down && body.scrollTop <= 0) win.classList.remove('is-scrolled');
    }, true);
    // The bar of Slide steps back to a line when nothing moves for a while.
    if (win.classList.contains('vw--slide')) {
      var rest, wake = function () { win.classList.remove('is-idle'); clearTimeout(rest); rest = setTimeout(function () { if (!win.querySelector('.tbar:is(:hover,:focus-within),' + VW_OPEN)) win.classList.add('is-idle'); }, 4000); };
      ['pointermove', 'pointerdown', 'keydown'].forEach(function (k) { win.addEventListener(k, wake); });
      win.addEventListener('pointerleave', function () { clearTimeout(rest); win.classList.remove('is-idle'); });
    }
  });
})();
