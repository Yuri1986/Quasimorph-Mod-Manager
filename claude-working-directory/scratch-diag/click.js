const { chromium, webkit } = require('playwright');
const fs = require('fs');
const urls = ['https://steamcommunity.com/app/2059170/workshop/?l=polish', 'https://steamcommunity.com/workshop/browse/?appid=2059170&l=polish'];
(async () => {
  const scripts = { none: null, old: fs.readFileSync('workshop-old.js', 'utf8'), fixed: fs.readFileSync(process.argv[2], 'utf8') };
  for (const engine of [chromium, webkit]) for (const url of urls) for (const [mode, script] of Object.entries(scripts)) {
    const browser = await engine.launch();
    const page = await (await browser.newContext({ locale: 'pl-PL' })).newPage();
    const errors = [];
    page.on('pageerror', e => errors.push(e.message.slice(0, 60)));
    await page.addInitScript(() => { window.invokeCSharpAction = () => {}; });
    await page.goto(url, { waitUntil: 'load' });
    if (script) { await page.evaluate(script); await page.evaluate('window.qmmSetState({installed:[],queued:[]})'); }
    await page.waitForTimeout(10000);
    const r = await page.evaluate(() => {
      const els = [...document.querySelectorAll('button, a, div')];
      const props = els.filter(e => Object.keys(e).some(k => k.startsWith('__reactProps$'))).length;
      const ssr = !!document.querySelector('script[src*="/public/ssr/"], link[href*="/public/ssr/"]');
      return { badges: document.querySelectorAll('.qmm-badge').length, reactPropsEls: props, ssr, styleEls: document.querySelectorAll('#qmm-style').length, adopted: document.adoptedStyleSheets ? document.adoptedStyleSheets.length : -1 };
    });
    console.log(engine.name(), url.includes('browse') ? 'browse' : 'hub', mode.padEnd(5), JSON.stringify(r), 'errors=', JSON.stringify(errors));
    await browser.close();
  }
})();
