const { chromium } = require('playwright');
const fs = require('fs');
(async () => {
  const script = fs.readFileSync(process.argv[2], 'utf8');
  for (const inject of [false, true]) {
    const browser = await chromium.launch();
    const ctx = await browser.newContext({ locale: 'pl-PL' });
    const page = await ctx.newPage();
    page.on('console', m => console.log('  console:', m.type(), m.text().slice(0, 300)));
    page.on('pageerror', e => console.log('  pageerror:', e.message));
    page.on('request', r => { if (r.method() !== 'GET' || /cookie/i.test(r.url())) console.log('  req', r.method(), r.url(), r.isNavigationRequest() ? 'NAV frame=' + (r.frame() === page.mainFrame() ? 'main' : 'sub') : ''); });
    page.on('response', async r => { if (/cookie/i.test(r.url())) { let b=''; try { b = (await r.text()).slice(0,300);} catch {} console.log('  resp', r.status(), r.url(), b); } });
    page.on('framenavigated', f => console.log('  framenav', f === page.mainFrame() ? 'main' : 'sub', f.url()));
    await page.addInitScript(() => { window.invokeCSharpAction = m => console.log('QMM->' + m); });
    console.log('==== inject workshop.js =', inject);
    await page.goto('https://steamcommunity.com/app/2059170/workshop/?l=polish', { waitUntil: 'load' });
    if (inject) { await page.evaluate(script); await page.evaluate('window.qmmSetState({installed:[],queued:[]})'); await page.waitForTimeout(1500); }
    const info = await page.evaluate(() => {
      const els = [...document.querySelectorAll('[id*=ookie],[class*=ookie]')];
      return els.slice(0, 15).map(e => `${e.tagName}#${e.id}.${e.className} display=${getComputedStyle(e).display} onclick=${(e.getAttribute('onclick')||'').slice(0,200)} html=${e.outerHTML.slice(0,200)}`);
    });
    console.log(info.join('\n'));
    const btn = page.locator('#acceptAllButton, .cookiepreferences_popup .btn_blue_steamui').first();
    if (await btn.count()) {
      const html = await page.evaluate(() => { const p = document.querySelector('#cookiePrefPopup, .cookiepreferences_popup'); return p ? p.outerHTML.slice(0, 3000) : 'none'; });
      console.log('POPUP HTML:', html);
      const box = await btn.boundingBox(); console.log('button box', JSON.stringify(box));
      const top = await page.evaluate(b => { const e = document.elementFromPoint(b.x + b.width/2, b.y + b.height/2); return e ? e.outerHTML.slice(0,200) : 'null'; }, box);
      console.log('element at button center:', top);
      await btn.click({ timeout: 5000 }).catch(e => console.log('click failed', e.message));
      await page.waitForTimeout(4000);
      const still = await page.evaluate(() => { const p = document.querySelector('#cookiePrefPopup, .cookiepreferences_popup'); return p ? getComputedStyle(p).display : 'gone'; });
      console.log('after click popup display:', still, 'url', page.url());
      console.log('cookies:', (await ctx.cookies()).map(c => c.domain + ':' + c.name + '=' + c.value.slice(0,80)).join(' | '));
    } else console.log('no cookie button found');
    await browser.close();
  }
})();
