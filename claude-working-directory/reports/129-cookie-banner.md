# Steam cookie banner in the Workshop browser (RC1 run, 2026-12-04)

## Symptom

In the Workshop browser, Steam's cookie banner ("Akceptuj wszystkie" / "Odrzuć wszystkie" in Polish) can't be closed:
both buttons do nothing.

## Cause: Steam's own Content-Security-Policy

Checked on a GitHub runner with Playwright (Chromium and WebKit, fresh profile), since the cloud proxy blocks
steamcommunity.com.

- The banner on the React hub and browse pages is a `<dialog>`. Each button runs `await H(bAllow); dialog.close()`, where
  `H` POSTs to `STORE_BASE_URL + "account/ajaxsetcookiepreferences"` (`https://store.steampowered.com/...`) with
  `fetch(..., {credentials: "include"})`.
- The page's `Content-Security-Policy` has `connect-src 'self' https://cdn.fastly.steamstatic.com
  https://api.steampowered.com/ https://steamcommunity.com/ https://login.steampowered.com/ https://sketchfab.com`, with
  no `store.steampowered.com`. The browser refuses the request ("violates the following Content Security Policy
  directive"), `fetch` rejects, and `close()` never runs.
- The same request, run from the page, fails the same way in Chromium and WebKit, with or without store cookies. It
  doesn't depend on QMM, WebView2 or the injected script.
- The banner shows only where Steam asks for consent (`cookiePrefs.preference_state` 4); a US runner gets 0 and no
  banner, so the click itself couldn't be replayed there.

## Fix

`workshop.js` (version 2) hides the banner with its own style rules: `dialog:has(a[href*="/account/cookiepreferences"])`
and `#cookiePrefPopup` (the older pages' banner), each in a rule of its own so an engine without `:has` keeps the other
rules. No choice reaches Steam, so optional cookies stay off, as with "Reject all". The alternative, sending the user to
`store.steampowered.com/account/cookiepreferences` inside QMM (whose own CSP allows the request and the transfer to the
community), would need a navigation-policy exception and couldn't be verified from a US runner.

## Side finding (not changed)

On the same pages the script's badges are added before React has hydrated the server-rendered markup, so React logs
error #418 and renders the page again on the client. The badges come back through the observer and the page keeps
working (React attaches its handlers either way), so this was left alone. A fix would wait for each tile's link to get
React's `__reactFiber$` property before badging it.
