/* Vaporsoft design system · behaviour layer (v12, 22 Dec 2026)
 * One small script that makes the static component markup respond:
 * segmented groups, tabs, checkboxes, radios, switches, chips, options,
 * accordions, steppers, removable chips, dismissable messages, copy
 * buttons, sliders, the compare slider, scroll rails, the date picker,
 * the pager, window chrome, the theme switch, selects, code inputs and
 * tag inputs. Event delegation on the document, so it
 * works for markup added later. No dependencies. Load once:
 *   <script src="js/vaporsoft.js" defer></script>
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
  function selPick(o) {
    var lb = closest(o, '[role=listbox]'), b = lb.previousElementSibling;
    lb.querySelectorAll('[role=option]').forEach(function (x) { var on = x === o; x.setAttribute('aria-selected', on); x.classList.toggle('on', on); x.classList.toggle('hi', on); });
    var v = b.querySelector('span'); if (v) v.textContent = o.textContent.trim();
    selOpen(b, false); b.focus();
  }

  // ---- Code input -------------------------------------------------------------
  // A real input over the boxes (.otp>input) holds the code; the boxes show it.
  function otpPaint(inp) {
    var cells = closest(inp, '.otp').querySelectorAll('span'), v = inp.value, focused = doc.activeElement === inp;
    cells.forEach(function (c, i) { c.textContent = v.charAt(i); c.classList.toggle('on', focused && i === v.length); });
  }

  // ---- Tag input --------------------------------------------------------------
  function addTag(inp, text) {
    var box = inp.parentElement, chips = box.querySelectorAll('.chip');
    if (!text || Array.prototype.some.call(chips, function (c) { return c.firstChild && c.firstChild.textContent.trim().toLowerCase() === text.toLowerCase(); })) return;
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

    // Window chrome: caption keys (see the Window chrome kit block at the end).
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
      if (!disabled(el)) pressOne(el, 'button,.btn');
      return;
    }
    // Plain tags toggle when they are links.
    if ((el = closest(t, 'a.tag'))) { el.classList.toggle('on'); return; }
    // Stand-alone toggle buttons.
    if ((el = closest(t, '.btn[aria-pressed],button[aria-pressed]'))) {
      if (!disabled(el)) { var on = el.getAttribute('aria-pressed') !== 'true'; el.setAttribute('aria-pressed', on); el.classList.toggle('on', on); }
      return;
    }
    // Tabs.
    if ((el = closest(t, '[role=tab],.tabs>button,.cw-tabs>button,.cs-tab,.dc-tab'))) {
      if (!disabled(el)) selectOne(el, '[role=tab],button,.cs-tab,.dc-tab');
      return;
    }
    // Options in lists, comboboxes and the command palette.
    if ((el = closest(t, '[role=option],.opt,.cb7-i,.cp7-i'))) {
      if (disabled(el)) return;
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
      if (chip) { chip.style.transition = 'opacity .14s'; chip.style.opacity = '0'; setTimeout(function () { chip.remove(); if (back) back.focus(); }, 140); }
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
    // Number with unit: the small up and down keys.
    if ((el = closest(t, '.nm7 .st button'))) {
      var inp = closest(el, '.nm7').querySelector('input'); var nv = parseFloat(inp.value) || 0;
      inp.value = String(nv + (el.getAttribute('aria-label') === 'Less' ? -1 : 1)); return;
    }
    // Checkboxes, radios and switches drawn as spans.
    if ((el = closest(t, '.ch,.cbx,.rdo,.swi,[role=switch],[role=checkbox],[role=radio]'))) {
      if (disabled(el)) return;
      var ctl = el.matches('.cbx,.rdo,.swi,[role=switch],[role=checkbox],[role=radio]') ? el : el.querySelector('.cbx,.rdo,.swi');
      if (!ctl) return;
      if (ctl.matches('.rdo,[role=radio]')) {
        var grp = closest(ctl, '.rw,[role=radiogroup],.cl') || ctl.parentElement.parentElement;
        grp.querySelectorAll('.rdo,[role=radio]').forEach(function (r) { r.classList.toggle('on', r === ctl); if (r.hasAttribute('aria-checked')) r.setAttribute('aria-checked', r === ctl); });
      } else {
        var now = !ctl.classList.contains('on') || ctl.classList.contains('mid');
        ctl.classList.remove('mid'); ctl.classList.toggle('on', now);
        if (ctl.classList.contains('cbx') && now && !ctl.querySelector('svg')) ctl.innerHTML = CHECK;
        if (ctl.hasAttribute('aria-checked')) ctl.setAttribute('aria-checked', now);
        var lbl = ctl.parentElement && ctl.parentElement.querySelector('.st-v,.sw-st');
        if (lbl) lbl.textContent = now ? 'On' : 'Off';
      }
      return;
    }
    // Accordion.
    if ((el = closest(t, '.acc-s'))) { var it = el.parentElement; it.classList.toggle('op'); el.setAttribute('aria-expanded', it.classList.contains('op')); return; }
    // Number stepper.
    if ((el = closest(t, '.num button'))) {
      var out = el.parentElement.querySelector('output'); if (!out) return;
      var node = out.firstChild; var v = parseFloat((node.textContent || '0').replace(/,/g, '')) || 0;
      var step = v >= 100 ? 50 : 1; v += el.getAttribute('aria-label') === 'Less' ? -step : step; if (v < 0) v = 0;
      node.textContent = String(v); return;
    }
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
    // Date picker: pick a day, step months.
    if ((el = closest(t, '.cal-g span'))) {
      if (el.classList.contains('o')) return;
      closest(el, '.cal-g').querySelectorAll('span').forEach(function (d) { d.classList.remove('sl', 'rg'); });
      el.classList.add('sl'); return;
    }
    if ((el = closest(t, '.cal-h button'))) {
      var months = ['January','February','March','April','May','June','July','August','September','October','November','December'];
      var h = el.parentElement, tn = Array.prototype.find.call(h.childNodes, function (n) { return n.nodeType === 3 && /\d{4}/.test(n.textContent); });
      if (!tn) return; var m = tn.textContent.trim().split(' '), mi = months.indexOf(m[0]), y = +m[1];
      mi += el.getAttribute('aria-label') === 'Previous month' ? -1 : 1; if (mi < 0) { mi = 11; y--; } if (mi > 11) { mi = 0; y++; }
      tn.textContent = months[mi] + ' ' + y; return;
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
    if ((e.key === 'Enter' || e.key === ',') && inp.value.trim()) { e.preventDefault(); addTag(inp, inp.value.replace(/,/g, '').trim()); inp.value = ''; }
    else if (e.key === 'Backspace' && !inp.value) { var chips = inp.parentElement.querySelectorAll('.chip'); if (chips.length) chips[chips.length - 1].remove(); }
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
    if (!el.matches || el.matches('button,a,input,textarea,select,[contenteditable]')) return;
    if (!el.matches('[role=checkbox],[role=radio],[role=switch],[role=button],[role=tab],[role=option],.acc-s')) return;
    e.preventDefault(); el.click();
  });

  // Arrow keys move through tabs and segmented groups, and step sliders.
  doc.addEventListener('keydown', function (e) {
    if (['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'].indexOf(e.key) < 0) return;
    var sl = closest(e.target, '.sld');
    if (sl && e.target === sl) {
      var th = sl.querySelector('.th'); if (!th) return;
      var d = e.key === 'ArrowLeft' || e.key === 'ArrowDown' ? -1 : 1, ticks = sl.querySelectorAll('.tc');
      setSlider(sl, thumbAt(sl, th) + d * (ticks.length > 1 ? 100 / (ticks.length - 1) : 1), th); e.preventDefault(); return;
    }
    var el = closest(e.target, '[role=tab],.tabs>button,.seg>button,.tgl>button,.seg2>button,.amt>button'); if (!el) return;
    var all = siblings(el, 'button'), i = all.indexOf(el);
    var n = all[(i + (e.key === 'ArrowLeft' || e.key === 'ArrowUp' ? -1 : 1) + all.length) % all.length];
    n.focus(); n.click(); e.preventDefault();
  });

  // Sliders, the compare slider and scroll rails: drag.
  function pct(el, x) { var r = el.getBoundingClientRect(); return Math.max(0, Math.min(100, (x - r.left) / r.width * 100)); }
  // Where a thumb sits, in percent, whether set inline or through --v.
  function thumbAt(s, t) { var r = t.getBoundingClientRect(); return pct(s, r.left + r.width / 2); }
  function setSlider(s, p, thumb) {
    var ths = s.querySelectorAll('.th'), fl = s.querySelector('.fl'), ticks = s.querySelectorAll('.tc');
    p = Math.max(0, Math.min(100, p));
    if (ticks.length > 1) { var stepw = 100 / (ticks.length - 1); p = Math.round(p / stepw) * stepw; }
    var ps = Array.prototype.map.call(ths, function (t) { return t === thumb ? p : thumbAt(s, t); });
    thumb.style.left = p + '%';
    ps.sort(function (a, b) { return a - b; });
    if (s.hasAttribute('aria-valuenow')) s.setAttribute('aria-valuenow', Math.round(p));
    if (fl) { if (ps.length > 1) { fl.style.left = ps[0] + '%'; fl.style.width = (ps[ps.length - 1] - ps[0]) + '%'; } else { fl.style.left = '0'; fl.style.width = p + '%'; } }
  }
  doc.addEventListener('pointerdown', function (e) {
    var s = closest(e.target, '.sld'), c = closest(e.target, '.cmpr'), rail = closest(e.target, '.scr2 .rail');
    if (!s && !c && !rail) return;
    e.preventDefault();
    var thumb = null;
    if (s) {
      if (s.hasAttribute('tabindex')) s.focus(); // the click is kept from focusing it, so arrows still work after a drag
      var p0 = pct(s, e.clientX);
      var near = Array.prototype.reduce.call(s.querySelectorAll('.th'), function (best, t) { var d = Math.abs(thumbAt(s, t) - p0); return !best || d < best.d ? { t: t, d: d } : best; }, null);
      if (!near) return; thumb = near.t;
    }
    function move(ev) {
      if (s) setSlider(s, pct(s, ev.clientX), thumb);
      if (c) c.style.setProperty('--x', pct(c, ev.clientX) + '%');
      if (rail) { var box = closest(rail, '.scr2').querySelector('.c'), r = rail.getBoundingClientRect(); box.scrollTop = (ev.clientY - r.top) / r.height * (box.scrollHeight - box.clientHeight); }
    }
    move(e);
    if (rail) rail.classList.add('on');
    function up() { doc.removeEventListener('pointermove', move); doc.removeEventListener('pointerup', up); if (rail) rail.classList.remove('on'); }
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
  // restore, close, pin, fullscreen, collapse, and "resize" (with detail.edge)
  // from the resize edges. A host (Electron, Tauri, WebView2) listens and calls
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
})();
