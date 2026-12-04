const { chromium, webkit } = require('playwright');
const hub = 'https://steamcommunity.com/app/2059170/workshop/?l=polish';
const probe = async () => {
  const m = /(?:^|; )sessionid=([^;]+)/.exec(document.cookie);
  const out = { sessionCookie: m ? m[1].slice(0, 6) + '…' : null, gSession: typeof g_sessionID !== 'undefined' ? String(g_sessionID).slice(0, 6) + '…' : null };
  const n = new FormData(); n.set('bAllow', '0'); n.set('sessionId', m ? m[1] : '');
  try {
    const r = await fetch('https://store.steampowered.com/account/ajaxsetcookiepreferences', { method: 'POST', credentials: 'include', body: n });
    out.ok = r.ok; out.status = r.status; out.type = r.type; out.redirected = r.redirected; out.url = r.url;
    out.body = (await r.text()).slice(0, 300);
  } catch (e) { out.rejected = String(e); }
  return out;
};
(async () => {
  for (const engine of [chromium, webkit]) {
    const browser = await engine.launch();
    const ctx = await browser.newContext({ locale: 'pl-PL' });
    const page = await ctx.newPage();
    page.on('console', m => { if (m.type() === 'error') console.log('   console.error', m.text().slice(0, 300)); });
    page.on('response', r => { if (/ajaxsetcookie|transfer/i.test(r.url())) console.log('   resp', r.status(), r.url(), JSON.stringify(r.headers()).slice(0, 600)); });
    await page.goto(hub, { waitUntil: 'load' });
    console.log(engine.name(), 'fresh profile, community only:', JSON.stringify(await page.evaluate(probe)));
    await page.goto('https://store.steampowered.com/', { waitUntil: 'load' });
    await page.goto(hub, { waitUntil: 'load' });
    console.log(engine.name(), 'after visiting the store once:', JSON.stringify(await page.evaluate(probe)));
    console.log(engine.name(), 'cookies:', (await ctx.cookies()).map(c => c.domain + ':' + c.name).join(' '));
    await browser.close();
  }
})();
