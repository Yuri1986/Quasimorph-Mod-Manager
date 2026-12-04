const { chromium } = require('playwright');
const hub = 'https://steamcommunity.com/app/2059170/workshop/?l=polish';
const dialogState = () => [...document.querySelectorAll('dialog')].map(d => ({ open: d.open, hasPrefsLink: !!d.querySelector('a[href*="cookiepreferences"]'), buttons: [...d.querySelectorAll('button')].map(b => b.textContent.trim()) }));
(async () => {
  const browser = await chromium.launch();
  const ctx = await browser.newContext({ locale: 'pl-PL' });
  const page = await ctx.newPage();
  page.on('console', m => { if (m.type() === 'error') console.log('   console.error', m.text().slice(0, 200)); });
  page.on('response', r => { if (/cookiepref|transfer/i.test(r.url())) console.log('   resp', r.request().method(), r.status(), r.url().slice(0, 150)); });
  const resp = await page.goto(hub, { waitUntil: 'load' });
  console.log('CSP:', resp.headers()['content-security-policy']);
  const html = await resp.text();
  console.log('preference_state mentions:', (html.match(/.{0,80}preference_state.{0,80}/g) || []).slice(0, 3).join(' || '));
  await page.waitForTimeout(6000);
  console.log('hub dialogs after 6s:', JSON.stringify(await page.evaluate(dialogState)));
  const btn = page.locator('dialog[open] button').first();
  if (await btn.count()) { await btn.click(); await page.waitForTimeout(3000); console.log('after clicking first button:', JSON.stringify(await page.evaluate(dialogState))); }
  // The store's own preferences page.
  const s = await page.goto('https://store.steampowered.com/account/cookiepreferences/?l=polish', { waitUntil: 'load' });
  console.log('store page status', s.status(), page.url());
  console.log('store CSP connect-src:', ((s.headers()['content-security-policy'] || '').match(/connect-src[^;]*/) || [''])[0].slice(0, 600));
  const storeButtons = await page.evaluate(() => [...document.querySelectorAll('button, .btn_blue_steamui, .btn_grey_steamui, [id*=ccept], [id*=eject]')].map(b => (b.id || b.className).toString().slice(0, 60) + ':' + b.textContent.trim().slice(0, 40)).slice(0, 30));
  console.log('store buttons:', JSON.stringify(storeButtons));
  const reject = page.locator('#rejectAllButton, button:has-text("Odrzuć wszystkie"), div.btn_grey_steamui:has-text("Odrzuć")').first();
  if (await reject.count()) { await reject.click(); await page.waitForTimeout(4000); console.log('clicked reject on store page'); } else console.log('no reject on store page');
  console.log('cookies:', (await ctx.cookies()).filter(c => /cookie|pref|consent/i.test(c.name)).map(c => c.domain + ':' + c.name + '=' + c.value.slice(0, 60)).join(' | '));
  await page.goto(hub, { waitUntil: 'load' });
  await page.waitForTimeout(6000);
  console.log('hub dialogs after store choice:', JSON.stringify(await page.evaluate(dialogState)));
  await browser.close();
})();
