/* Vaporsoft design system · behaviour layer (v12, 22 Dec 2026)
 * One small script that makes the static component markup respond:
 * segmented groups, tabs, checkboxes, radios, switches, chips, options,
 * accordions, steppers, removable chips, dismissable messages, copy
 * buttons, sliders, the compare slider, scroll rails, the date picker,
 * the pager and window chrome. Event delegation on the document, so it
 * works for markup added later. No dependencies. Load once:
 *   <script src="js/vaporsoft.js" defer></script>
 */
(function () {
  if (window.__vaporsoftBehaviour) return;
  window.__vaporsoftBehaviour = true;
  var doc = document;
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
    if (label) { var svg = el.querySelector('svg'); el.innerHTML = (svg ? svg.outerHTML : '') + label; }
    clearTimeout(el.__t);
    el.__t = setTimeout(function () { el.innerHTML = keep; if (!had) el.classList.remove(cls); }, ms || 1600);
  }

  doc.addEventListener('click', function (e) {
    var t = e.target, el;

    // Window chrome: minimise, maximise, close, pin.
    if ((el = closest(t, '.vc-b[data-act]'))) {
      var win = closest(el, '.vw'); if (!win) return;
      var act = el.getAttribute('data-act');
      if (act === 'min') win.classList.toggle('is-min');
      if (act === 'max') { win.classList.toggle('is-max'); el.setAttribute('aria-label', win.classList.contains('is-max') ? 'Restore' : 'Maximise'); }
      if (act === 'close') { win.classList.add('is-closed'); }
      if (act === 'pin') { el.classList.toggle('on'); el.setAttribute('aria-pressed', el.classList.contains('on') ? 'true' : 'false'); }
      return;
    }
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
      var chip = closest(el, '.chip,.tag,.bdg,.lchip'); if (chip) { chip.style.transition = 'opacity .14s'; chip.style.opacity = '0'; setTimeout(function () { chip.remove(); }, 140); }
      return;
    }
    // Dismiss banners, notices and toasts.
    if ((el = closest(t, '[aria-label=Dismiss],[aria-label=Close].nt-x'))) {
      var box = closest(el, '.bnr,.ntc,.toast,.nt,.ntf,.callout'); if (box) { box.style.transition = 'opacity .16s'; box.style.opacity = '0'; setTimeout(function () { box.hidden = true; }, 160); }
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
})();
