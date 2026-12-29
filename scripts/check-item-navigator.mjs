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
  await click('#nav [data-item-step="1"]');
  assert.equal((await state()).events.length, 2);
  await evaluate('document.getElementById("nav").focus()');
  await key('Home',36);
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
  console.log('ItemNavigator: pointer, keyboard, disabled bounds, re-render, dynamic inventory, user event and accessible count passed.');
} finally { await close(); }
