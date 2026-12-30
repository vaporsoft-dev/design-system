// Exercise the delivered HTML, CSS and delegated script with an isolated headless browser.
import assert from 'node:assert/strict';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { openChrome } from './chrome.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const at = process.argv.indexOf('--shots');
const shots = at === -1 ? null : process.argv[at + 1];
if (shots) mkdirSync(shots, { recursive: true });
const { url, send, close } = await openChrome(root);
try {
  const { result: { targetId } } = await send('Target.createTarget', { url: 'about:blank' });
  const { result: { sessionId } } = await send('Target.attachToTarget', { targetId, flatten: true });
  const call = (method, params = {}) => send(method, params, sessionId);
  const evaluate = async (expression) => {
    const { result } = await call('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const frame = 'new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))';
  const waitForRender = async (code) => evaluate('(async () => {' + code + '; await ' + frame + '})()');
  const state = () => evaluate('window.navState()');
  const click = async (selector) => {
    const point = await evaluate('(() => { const r = document.querySelector(' + JSON.stringify(selector) + ').getBoundingClientRect(); return {x:r.x+r.width/2,y:r.y+r.height/2}; })()');
    await call('Input.dispatchMouseEvent', { type: 'mousePressed', button: 'left', clickCount: 1, ...point });
    await call('Input.dispatchMouseEvent', { type: 'mouseReleased', button: 'left', clickCount: 1, ...point });
  };
  const key = async (name, code) => {
    const params = { key: name, code: name, windowsVirtualKeyCode: code, nativeVirtualKeyCode: code };
    await call('Input.dispatchKeyEvent', { type: 'keyDown', ...params });
    await call('Input.dispatchKeyEvent', { type: 'keyUp', ...params });
  };
  await call('Page.enable');
  await call('Page.navigate', { url: url + '/scripts/filescheck.html' });
  for (let attempt = 0; attempt < 100; attempt++) {
    if (await evaluate('document.readyState === "complete" && !!window.filesCheck').catch(() => false)) break;
    await new Promise(r => setTimeout(r, 50));
  }
  await waitForRender("const markup = await (await fetch('/components/ItemNavigator/snippet.html')).text();"
    + "document.body.innerHTML = '<main style=\"padding:24px\"><h2>Item navigator</h2><div id=\"surface\" style=\"display:grid;gap:12px;width:160px\"></div></main>';"
    + "surface.innerHTML = markup; const nav = document.querySelector('.item-nav'); nav.id = 'nav'; window.navEvents = [];"
    + "nav.addEventListener('vs:itemnavigate', e => navEvents.push(e.detail));"
    + "window.navState = () => ({index:+nav.dataset.selectedIndex, text:nav.querySelector('.item-nav-position').textContent, previous:nav.querySelector('[data-item-step=\"-1\"]').disabled, next:nav.querySelector('[data-item-step=\"1\"]').disabled, events:navEvents.slice()});");
  assert.deepEqual(await state(), {index:0,text:'1 of 3',previous:true,next:false,events:[]});
  await click('#nav [data-item-step="1"]');
  assert.deepEqual(await state(), {index:1,text:'2 of 3',previous:false,next:false,events:[{count:3,index:1}]});
  await click('#nav [data-item-step="1"]');
  assert.equal((await state()).text, '3 of 3');
  assert.equal((await state()).next, true);
  assert.equal(await evaluate("document.activeElement.id === 'nav' && !document.activeElement.matches(':focus-visible')"), true);
  assert.equal(await evaluate("!!document.querySelector('#nav .item-nav-boundary')"), true);
  assert.equal(await evaluate("getComputedStyle(document.querySelector('#nav .item-nav-boundary')).width"), '22px');
  assert.equal(await evaluate("document.querySelector('#nav .item-nav-boundary').parentElement.dataset.itemStep"), '1');
  assert.equal(await evaluate("document.querySelector('#nav .item-nav-boundary').getBoundingClientRect().left >= document.querySelector('#nav .item-nav-position').getBoundingClientRect().right"), true);
  await evaluate("Promise.allSettled(document.querySelector('#nav .item-nav-boundary').getAnimations().map(a => a.finished))");
  assert.equal(await evaluate("!!document.querySelector('#nav .item-nav-boundary')"), false);
  await click('#nav [data-item-step="1"]');
  assert.equal((await state()).events.length, 2);
  await evaluate('document.getElementById("nav").focus()');
  await call('Emulation.setEmulatedMedia', {features:[{name:'prefers-reduced-motion',value:'reduce'}]});
  await key('Home',36);
  assert.equal(await evaluate("!!document.querySelector('#nav .item-nav-boundary')"), false);
  assert.equal(await evaluate("document.activeElement.matches(':focus-visible')"), true);
  await call('Emulation.setEmulatedMedia', {features:[]});
  assert.equal((await state()).index, 0);
  await key('ArrowLeft',37);
  assert.equal((await state()).events.length, 3);
  await key('ArrowRight',39);
  assert.equal((await state()).index, 1);
  await key('End',35);
  assert.equal((await state()).index, 2);
  await waitForRender("nav.dataset.itemCount = '1'");
  assert.deepEqual((await state()), {index:0,text:'1 of 1',previous:true,next:true,events:[{count:3,index:1},{count:3,index:2},{count:3,index:0},{count:3,index:1},{count:3,index:2}]});
  await waitForRender("nav.dataset.itemCount = '0'");
  assert.equal((await state()).text, '0 of 0');
  assert.equal((await state()).index, -1);
  await waitForRender("nav.dataset.itemCount = '50'; nav.dataset.selectedIndex = '150'");
  assert.equal((await state()).text, '50 of 50');
  assert.equal((await state()).events.length, 5); // Programmatic changes never emit a user-navigation event.
  await waitForRender("nav.dataset.itemCount = '2'; nav.dataset.selectedIndex = '0';"
    + "const markup = (await (await fetch('/components/ItemNavigator/snippet.html')).text()).replace('data-item-count=\"3\"','data-item-count=\"0\"');"
    + "surface.insertAdjacentHTML('beforeend', markup); surface.insertAdjacentHTML('beforeend', markup.replace('data-item-count=\"0\"','data-item-count=\"1\"'));");
  assert.deepEqual(await evaluate('[...document.querySelectorAll(".item-nav-position")].map(p=>p.textContent)'), ['1 of 2','0 of 0','1 of 1']);
  assert.equal(await evaluate('document.querySelector("#nav .item-nav-position").getAttribute("aria-live")'), 'polite');
  const width = await evaluate('document.getElementById("nav").getBoundingClientRect().width');
  assert.ok(width > 0 && width <= 160, 'The two-item navigator fits a narrow detail heading.');
  await evaluate('document.getElementById("nav").classList.add("framed")');
  const point = await evaluate('(() => { const r = document.getElementById("nav").querySelectorAll("button")[1].getBoundingClientRect(); return {x:r.x+r.width/2,y:r.y+r.height/2}; })()');
  await call('Input.dispatchMouseEvent', { type:'mouseMoved', x:1, y:1 });
  const rest = await evaluate('getComputedStyle(document.getElementById("nav").querySelectorAll("button")[1]).backgroundColor');
  await call('Input.dispatchMouseEvent', { type:'mouseMoved', ...point });
  await evaluate(frame);
  const hover = await evaluate('getComputedStyle(document.getElementById("nav").querySelectorAll("button")[1]).backgroundColor');
  assert.notEqual(rest, hover, 'Framed navigation has the same visible hover fill as a ghost button.');
  await evaluate('document.getElementById("nav").querySelectorAll("button")[1].focus()');
  await key('End',35);
  assert.equal(await evaluate('document.activeElement.id'), 'nav');
  assert.equal(await evaluate('getComputedStyle(document.activeElement).outlineStyle'), 'solid');

  await waitForRender("const markup = await (await fetch('/components/ItemNavigator/snippet.html')).text();"
    + "document.activeElement.blur(); surface.parentElement.style.cssText='padding:24px';"
    + "surface.style.cssText='display:grid;grid-template-columns:repeat(2,246px);gap:12px;width:max-content';"
    + "const title=surface.parentElement.querySelector('h2');title.style.margin='0 0 16px';title.textContent='One of several.';"
    + "surface.innerHTML=[['Card selection','Example item B',3,1],['Detail heading','Twelve available items',12,11],['Single item','No other items',1,0],['Empty collection','Nothing to select',0,-1]].map(([title,text,count,index])=>'<dl class=\"spec\"><div><dt>'+title+'</dt><dd>'+text+'</dd><dd>'+markup.replace('data-item-count=\"3\"','data-item-count=\"'+count+'\"').replace('data-selected-index=\"0\"','data-selected-index=\"'+index+'\"')+'</dd></div></dl>').join('');");
  for (const look of ['inline','framed']) {
    await waitForRender("surface.parentElement.querySelector('h2').textContent=" + JSON.stringify(look === 'inline' ? 'Inline navigation.' : 'Framed navigation.') + "; document.querySelectorAll('.item-nav').forEach(el => el.classList.toggle('framed'," + (look === 'framed') + "))");
    const geometry = await evaluate("[...document.querySelectorAll('.item-nav')].map(el=>{const box=el.getBoundingClientRect(), c=el.querySelector('.item-nav-position').getBoundingClientRect(), p=el.querySelector('[data-item-step=\"-1\"]').getBoundingClientRect(), n=el.querySelector('[data-item-step=\"1\"]').getBoundingClientRect(), one=getComputedStyle(el.querySelector('.item-nav-current')), two=getComputedStyle(el.querySelector('.item-nav-total')); return {left:box.left,right:box.right,height:box.height,prevWidth:p.width,prevHeight:p.height,nextWidth:n.width,nextHeight:n.height,count:c.left,prev:p.left,prevRight:p.right,next:n.left,nextRight:n.right,hierarchy:parseFloat(one.fontSize)>parseFloat(two.fontSize)&&one.color!==two.color};})");
    for (const g of geometry) {
      assert.ok(g.hierarchy, 'The selected number has its own stronger typography and accent.');
      assert.ok([g.height,g.prevWidth,g.prevHeight,g.nextWidth,g.nextHeight].every(n=>Math.abs(n-32)<1.5), 'Both looks and both buttons match the regular DS 32px control size.');
      assert.ok(Math.abs(g.right - g.nextRight) < 1.5, 'Next aligns flush to the trailing edge.');
      if (look === 'inline') {
        assert.ok(Math.abs(g.left - g.count) < 1.5, 'The inline count follows the leading edge.');
        assert.ok(g.prevRight <= g.next + 1, 'Independent arrow keys fit without overlap.');
      } else assert.ok(Math.abs(g.left - g.prev) < 1.5 && Math.abs(g.prevRight - g.count) < 1.5, 'The three framed cells join cleanly.');
    }
    for (const theme of ['light','dark']) {
      await waitForRender('document.documentElement.dataset.theme = ' + JSON.stringify(theme));
      for (const narrow of [false,true]) {
        await waitForRender("surface.parentElement.style.padding='" + (narrow ? '10px' : '24px') + "'; surface.style.gridTemplateColumns='" + (narrow ? '246px' : 'repeat(2,246px)') + "'");
        if (shots) {
          const { result: { data } } = await call('Page.captureScreenshot', { format:'png', clip:{x:0,y:0,width:narrow ? 280:600,height:narrow ? 580:340,scale:1} });
          writeFileSync(join(shots, 'ItemNavigator-web-' + look + '-' + theme + '-' + (narrow ? 'narrow' : 'wide') + '.png'), Buffer.from(data, 'base64'));
        }
      }
    }
  }
  // Compare the same selected endpoint at peak and at rest; only its arrow may change.
  for (const look of ['inline', 'framed']) for (const theme of ['light', 'dark']) {
    await waitForRender(`const markup = await (await fetch('/components/ItemNavigator/snippet.html')).text();
      document.documentElement.dataset.theme = '${theme}'; surface.innerHTML = markup;
      window.edgeNav = surface.querySelector('.item-nav'); edgeNav.id = 'edge';
      edgeNav.classList.toggle('framed', ${look === 'framed'});`);
    for (const step of [-1, 1]) {
      await waitForRender("edgeNav.dataset.selectedIndex = '1'");
      await click('#edge [data-item-step="' + step + '"]');
      const result = await evaluate(`(() => {
        const mark = edgeNav.querySelector('.item-nav-boundary'), button = mark.parentElement;
        const anim = mark.getAnimations()[0]; anim.pause(); anim.currentTime = 100;
        const m = mark.getBoundingClientRect(), b = button.getBoundingClientRect();
        const p = edgeNav.querySelector('.item-nav-position').getBoundingClientRect(), n = edgeNav.getBoundingClientRect();
        return {step: Number(button.dataset.itemStep), disabled:button.disabled, width:m.width, height:m.height,
          inside:m.left >= b.left && m.top >= b.top && m.right <= b.right && m.bottom <= b.bottom,
          apart:m.right < p.left || m.left > p.right,
          clip:{x:n.left,y:n.top,width:n.width,height:n.height,scale:1}};
      })()`);
      // Let ordinary disabled/hover transitions settle too, so screenshots isolate this cue.
      await evaluate("Promise.allSettled(edgeNav.getAnimations({subtree:true}).filter(a => a.playState !== 'paused' && a.effect.target !== edgeNav.querySelector('.item-nav-boundary')).map(a => a.finished))");
      assert.equal(result.step, step);
      assert.ok(result.disabled && result.inside && result.apart && result.width === 22 && result.height === 22);
      for (const phase of ['peak','rest']) {
        if (phase === 'rest') await waitForRender("edgeNav.querySelector('.item-nav-boundary').getAnimations()[0].finish()");
        if (shots) {
          const {result:{data}} = await call('Page.captureScreenshot', {format:'png',clip:result.clip});
          writeFileSync(join(shots, 'ItemNavigator-web-arrival-' + [look,theme,step,phase].join('-') + '.png'), Buffer.from(data,'base64'));
        }
      }
      assert.equal(await evaluate("!!edgeNav.querySelector('.item-nav-boundary')"), false);
    }
  }
  // A fixed total reserves enough mono glyphs and anchors the visible right edge when 9 turns to 10.
  for (const look of ['inline','framed']) {
    for (const theme of ['light','dark']) {
      await waitForRender("document.documentElement.dataset.theme = '" + theme + "'; surface.style.cssText='display:grid;gap:12px;width:160px';"
        + "const markup=await (await fetch('/components/ItemNavigator/snippet.html')).text(); surface.innerHTML=markup; window.digitNav=surface.querySelector('.item-nav'); digitNav.classList.toggle('framed'," + (look === 'framed') + ")");
      const bounds = () => evaluate("(() => {const current=digitNav.querySelector('.item-nav-current'), total=digitNav.querySelector('.item-nav-total'), position=digitNav.querySelector('.item-nav-position'), c=current.getBoundingClientRect(), t=total.getBoundingClientRect(), p=position.getBoundingClientRect(); const r=document.createRange();r.selectNodeContents(current);return {left:p.left,width:p.width,anchor:t.left,right:c.right,glyphRight:r.getBoundingClientRect().right,gap:t.left-c.right,numWidth:c.width,total:digitNav.dataset.itemCount};})()");
      for (const count of [12,50]) {
        await waitForRender("digitNav.dataset.itemCount="+count+";digitNav.dataset.selectedIndex='0'");
        const initial = await bounds();
        for (const n of [1,9,10,12,count]) {
          await waitForRender("digitNav.dataset.selectedIndex="+(n-1));
          const b = await bounds();
          for (const k of ['left','width','anchor','right','glyphRight','numWidth']) assert.ok(Math.abs(b[k]-initial[k])<1, k+' drifts on '+n+' of '+count+' in '+theme+' '+look);
          assert.ok(Math.abs(b.gap-8)<1, 'The numeral and of have a constant 8px gap');
        }
      }
      await waitForRender("const markup=await (await fetch('/components/ItemNavigator/snippet.html')).text();"
        + "surface.parentElement.style.cssText='padding:12px'; surface.parentElement.querySelector('h2').textContent='Stable position.';surface.style.cssText='display:grid;gap:12px;width:218px';"
        + "surface.innerHTML=[12,50].map(count=>'<dl class=\"spec\"><div><dt>'+count+' items</dt>'+[...new Set([1,9,10,12,count])].map(n=>'<dd>'+markup.replace('data-item-count=\"3\"','data-item-count=\"'+count+'\"').replace('data-selected-index=\"0\"','data-selected-index=\"'+(n-1)+'\"')+'</dd>').join('')+'</div></dl>').join('');"
        + "surface.querySelectorAll('.item-nav').forEach(nav=>nav.classList.toggle('framed',"+(look === 'framed')+"))");
      if (shots) {
        const { result: { data } }=await call('Page.captureScreenshot',{format:'png',clip:{x:0,y:0,width:244,height:520,scale:1}});
        writeFileSync(join(shots,'ItemNavigator-web-digits-'+look+'-'+theme+'.png'),Buffer.from(data,'base64'));
      }
      // Real DS SpecChip visuals, with illustrative component values only.
      await waitForRender("const markup=await (await fetch('/components/ItemNavigator/snippet.html')).text();"
        + "const samples=[['Graphics','gpu','Radeon RX 7600','8 GB GDDR6 · PCIe 4.0','Driver 24.10.1',2,0],['Displays','display','Demo Panel B','1920 × 1080 · 144 Hz','Secondary · Extended',2,1],['Processor','cpu','Demo 8-Core Processor','8 cores · 16 threads','3.80 GHz · Socket 1',2,0],['Memory','ram','DDR5 16 GB','5600 MT/s · DIMM B1','32 GB installed · 2 modules',2,1]];"
        + "const icons=await Promise.all(samples.map(async sample=>(await (await fetch('/icons/glyphs/current/devices-and-hardware/'+sample[1]+'.svg')).text()).replace(/^<\\?xml[^>]+>\\s*/,'')));"
        + "surface.parentElement.style.cssText='padding:24px';surface.parentElement.querySelector('h2').innerHTML='<span style=\"display:block;font:500 10px var(--font-mono);letter-spacing:.14em;color:var(--mute);margin-bottom:10px\">AKIRA / OVERVIEW • SAMPLE DATA</span>Main components.';"
        + "surface.style.cssText='display:grid;grid-template-columns:repeat(2,280px);gap:12px;width:max-content;margin-top:16px';"
        + "surface.innerHTML=samples.map(([title,glyph,name,detail,more,count,index],i)=>'<dl class=\"spec\"><div><dt>'+title+'</dt><dd style=\"font:600 16px var(--font-heading);white-space:normal\">'+icons[i]+name+'</dd><dd style=\"font:var(--text-mono-sm);color:var(--soft)\">'+detail+'</dd><dd style=\"font:var(--text-mono-sm);color:var(--soft)\">'+more+'</dd><dd style=\"margin-top:8px\">'+markup.replace('data-item-count=\"3\"','data-item-count=\"'+count+'\"').replace('data-selected-index=\"0\"','data-selected-index=\"'+index+'\"')+'</dd></div></dl>').join('');"
        + "surface.querySelectorAll('dd>svg').forEach(icon=>{icon.style.width='16px';icon.style.height='16px';icon.style.color='var(--carmine)'});surface.querySelectorAll('.item-nav').forEach(nav=>nav.classList.toggle('framed',"+(look === 'framed')+"))");
      if (shots) {
        const { result: { data } }=await call('Page.captureScreenshot',{format:'png',clip:{x:0,y:0,width:640,height:440,scale:1}});
        writeFileSync(join(shots,'ItemNavigator-web-Akira-overview-'+look+'-'+theme+'.png'),Buffer.from(data,'base64'));
      }
      await waitForRender("const markup=await (await fetch('/components/ItemNavigator/snippet.html')).text();"
        + "surface.parentElement.style.cssText='padding:16px';surface.parentElement.querySelector('h2').innerHTML='<span style=\"display:block;font:500 10px var(--font-mono);letter-spacing:.14em;color:var(--mute);margin-bottom:10px\">AKIRA / HARDWARE • SAMPLE</span>Displays.';"
        + "surface.style.cssText='display:grid;gap:12px;width:288px;margin-top:16px';surface.innerHTML='<h3 style=\"font-size:17px\">Demo Panel A</h3>'+markup.replace('data-item-count=\"3\"','data-item-count=\"2\"')+'<span style=\"font:500 10px var(--font-mono);letter-spacing:.14em;color:var(--mute)\">DISPLAY INFORMATION</span><dl class=\"dl-ld\"><div><dt>Resolution</dt><dd>3840 × 2160</dd></div><div><dt>Refresh</dt><dd>60 Hz</dd></div><div><dt>Role</dt><dd>Primary</dd></div><div><dt>Mode</dt><dd>Extended</dd></div></dl>';"
        + "surface.querySelectorAll('.item-nav').forEach(nav=>nav.classList.toggle('framed',"+(look === 'framed')+"))");
      if (shots) {
        const { result: { data } }=await call('Page.captureScreenshot',{format:'png',clip:{x:0,y:0,width:320,height:394,scale:1}});
        writeFileSync(join(shots,'ItemNavigator-web-Akira-detail-'+look+'-'+theme+'.png'),Buffer.from(data,'base64'));
      }
    }
  }
  console.log('ItemNavigator: pointer, keyboard, disabled bounds, re-render, dynamic inventory, user event, accessible count and stable numeral spacing passed.');
} finally { await close(); }
