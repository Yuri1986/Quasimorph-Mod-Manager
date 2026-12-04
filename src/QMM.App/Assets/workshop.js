// qmm-workshop-script: 2
// QMM Workshop page script (spec "In-page badges", "Required items").
//
// QMM runs this file in the Workshop browser after each completed navigation and after each History API address
// change. It is a convenience layer: when Steam changes its markup and a selector stops matching, the badges or the
// banner go missing, but the toolbar "Add to queue" keeps working. Edit the selectors below after a Steam redesign;
// no C# change is needed.
//
// The first line is the script's version. Raise it with every change (CI checks this on pull requests). A copy saved
// as <AppData>/workshop.js replaces this file only when its version is higher (the AppImage keeps this file
// read-only); an equal or lower version, or a copy without the line, is ignored and logged as a warning.
//
// Messages to QMM go through the web view's invokeCSharpAction as JSON:
//   {type:"add", id, title, url}      the user clicked "Add" on a tile or "Add to queue" on the banner
//   {type:"remove", id, title, url}   the user clicked "– Queued" (takes the item off the queue)
//   {type:"required", id, url, required:[{id, title}]}   the detail page's "Required items"
//   {type:"notiles", url}             a browse or hub page shows no item tiles (selectors broken?)
// QMM calls window.qmmSetState({installed:[ids], queued:[ids]}) after each navigation and each queue or library change.
//
// Steam's React pages (the hub and the browse page) are rendered on the server and then hydrated by React. A node added
// inside markup React hasn't hydrated yet makes hydration fail (React error #418), and React then leaves the page's own
// buttons without click handlers: the cookie banner's "Accept all" and "Reject all" did nothing. So on those pages a
// tile gets its badge only once React has hydrated its link (or after HYDRATION_WAIT_MS, if React never starts).
(function () {
  'use strict';

  // Safe to run more than once: a second run in the same document only redraws (the address may have changed).
  if (window.__qmmWorkshop) {
    window.__qmmWorkshop.refresh();
    return;
  }

  var SELECTORS = {
    itemLinks: 'a[href*="filedetails/?id="]',
    // Tile containers of Steam's older browse page. The React browse page and hub (2026-11-29) have hashed class
    // names, so there the tile is the largest ancestor that links to this item only.
    tiles: ['.workshopItem', '[data-publishedfileid]'],
    detailTitle: '.workshopItemTitle',
    // Steam's purchase and subscribe buttons, and the global header's "Install Steam" button. Hidden, not removed,
    // so the hiding survives re-renders.
    hidden: [
      '.general_btn.subscribe',
      '.subscribeCollection',
      '.game_area_purchase_game',
      '#SubscribeItemBtn',
      '.header_installsteam_btn'
    ],
    // "Required items" on detail pages. The containers are tried first; the heading text is the fallback.
    requiredContainers: '#RequiredItems, .requiredItemsContainer, .requiredItems',
    requiredHeading: /^required items$/i,
    // Marks a page that Steam renders on the server and React hydrates (its scripts load from /public/ssr/).
    serverRendered: 'script[src*="/public/ssr/"], link[href*="/public/ssr/"]'
  };

  var ID = /[?&]id=(\d{6,12})(?:[&#]|$)/;
  var DEBOUNCE_MS = 500;
  var NO_TILES_AFTER_MS = 5000;
  var HYDRATION_WAIT_MS = 30000;

  var state = { installed: {}, queued: {} };
  var drawing = false;
  var timer = null;
  var observer = null;
  var noTilesReported = false;
  var lastRequired = null;
  var startedAt = Date.now();
  var waitingForReact = false;

  function post(message) {
    try {
      invokeCSharpAction(JSON.stringify(message));
    } catch (e) {
      // No bridge (for example a plain browser): nothing to tell.
    }
  }

  function idFrom(href) {
    var match = ID.exec(href || '');
    return match ? match[1] : null;
  }

  function pageMode() {
    var path = location.pathname.toLowerCase();
    if (/\/(sharedfiles|workshop)\/filedetails\/?$/.test(path) && idFrom(location.search)) {
      return 'detail';
    }

    if (/\/workshop\/browse\/?$/.test(path)) {
      return 'browse';
    }

    if (/^\/app\/\d+\/workshop\/?$/.test(path)) {
      return 'hub';
    }

    return 'other';
  }

  function hasReactKey(node, prefix) {
    if (!node) {
      return false;
    }

    var keys = Object.keys(node);
    for (var i = 0; i < keys.length; i++) {
      if (keys[i].indexOf(prefix) === 0) {
        return true;
      }
    }

    return false;
  }

  // Whether nodes may be added inside `element` without breaking React's hydration: React has hydrated it, the page
  // isn't rendered on the server, or React hasn't started for too long.
  function mayChange(element) {
    if (hasReactKey(element, '__reactFiber$') || Date.now() - startedAt > HYDRATION_WAIT_MS) {
      return true;
    }

    var root = document.documentElement;
    var serverRendered = document.querySelector(SELECTORS.serverRendered) || hasReactKey(document, '__reactContainer$')
      || hasReactKey(root, '__reactContainer$') || hasReactKey(document.body, '__reactContainer$');
    return !serverRendered;
  }

  function isOwn(node) {
    return node && node.nodeType === 1 && (node.hasAttribute('data-qmm') || (node.closest && node.closest('[data-qmm]')));
  }

  function text(element) {
    return element ? (element.textContent || '').replace(/\s+/g, ' ').trim() : '';
  }

  function itemStatus(id) {
    if (state.queued[id]) {
      return 'queued';
    }

    return state.installed[id] ? 'installed' : 'add';
  }

  // The style goes in as an adopted style sheet, which adds no node to <head> for React's hydration to trip over. An
  // engine without adopted style sheets gets a <style> element instead.
  function ensureStyle() {
    var sheets = document.adoptedStyleSheets;
    if (sheets && window.CSSStyleSheet) {
      for (var i = 0; i < sheets.length; i++) {
        if (sheets[i].qmm) {
          return;
        }
      }

      try {
        var sheet = new CSSStyleSheet();
        sheet.replaceSync(css());
        sheet.qmm = true;
        document.adoptedStyleSheets = Array.prototype.slice.call(sheets).concat([sheet]);
        return;
      } catch (e) {
        // Constructable style sheets aren't supported: fall back to the element.
      }
    }

    if (document.getElementById('qmm-style')) {
      return;
    }

    var style = document.createElement('style');
    style.id = 'qmm-style';
    style.setAttribute('data-qmm', 'style');
    style.textContent = css();
    (document.head || document.documentElement).appendChild(style);
  }

  function css() {
    return (
      SELECTORS.hidden.join(',\n') + ' { display: none !important; }\n' +
      '.qmm-badge { position: absolute; top: 4px; right: 4px; z-index: 50; padding: 2px 8px; border-radius: 3px;' +
      ' font: bold 12px Arial, sans-serif; cursor: pointer; color: #fff; background: #5c7e10; border: 0; }\n' +
      '.qmm-badge[data-qmm-status="installed"] { background: #2a475e; cursor: default; }\n' +
      '.qmm-badge[data-qmm-status="queued"] { background: #b8860b; }\n' +
      '#qmm-banner { position: relative; z-index: 50; display: flex; align-items: center; gap: 12px; padding: 8px 16px;' +
      ' font: 14px Arial, sans-serif; color: #fff; background: #2a475e; }\n' +
      '#qmm-banner button { padding: 4px 12px; font: bold 13px Arial, sans-serif; color: #fff; background: #5c7e10;' +
      ' border: 0; border-radius: 3px; cursor: pointer; }\n' +
      '#qmm-banner[data-qmm-status="queued"] button { background: #b8860b; }\n');
  }

  function messageFor(status, id, title, url) {
    if (status === 'add') {
      return { type: 'add', id: id, title: title, url: url };
    }

    return status === 'queued' ? { type: 'remove', id: id, title: title, url: url } : null;
  }

  function onBadgeClick(event) {
    event.preventDefault();
    event.stopPropagation();
    var badge = event.currentTarget;
    var message = messageFor(badge.getAttribute('data-qmm-status'), badge.getAttribute('data-qmm-id'),
      badge.getAttribute('data-qmm-title'), badge.getAttribute('data-qmm-url'));
    if (message) {
      post(message);
    }
  }

  function linksTo(element, id) {
    var links = element.querySelectorAll(SELECTORS.itemLinks);
    for (var i = 0; i < links.length; i++) {
      var linked = idFrom(links[i].getAttribute('href'));
      if (linked && linked !== id) {
        return false;
      }
    }

    return true;
  }

  function tileFor(link, id) {
    for (var i = 0; i < SELECTORS.tiles.length; i++) {
      var known = link.closest(SELECTORS.tiles[i]);
      if (known && known !== link) {
        return known;
      }
    }

    // Otherwise the smallest ancestor that holds every link to this item within the largest ancestor that links to
    // this item only, so the image link and the title link of one tile share it (on the React pages they sit in
    // different nested .Panel elements) and a row holding a single tile isn't taken. The badge is a button, which
    // can't sit inside the link, so the tile is at least the link's parent.
    var outer = link.parentElement;
    while (outer.parentElement && outer.parentElement !== document.body && linksTo(outer.parentElement, id)) {
      outer = outer.parentElement;
    }

    var all = countLinks(outer, id);
    var tile = link.parentElement;
    while (tile !== outer && countLinks(tile, id) < all) {
      tile = tile.parentElement;
    }

    return tile;
  }

  function countLinks(element, id) {
    var links = element.querySelectorAll(SELECTORS.itemLinks);
    var count = 0;
    for (var i = 0; i < links.length; i++) {
      if (idFrom(links[i].getAttribute('href')) === id) {
        count++;
      }
    }

    return count;
  }

  function titleFor(tile, link) {
    var links = tile.querySelectorAll(SELECTORS.itemLinks);
    var best = '';
    for (var i = 0; i < links.length; i++) {
      var candidate = text(links[i]);
      if (candidate.length > best.length) {
        best = candidate;
      }
    }

    var image = tile.querySelector('img[alt]');
    return best || link.getAttribute('title') || (image ? image.getAttribute('alt') : '') || '';
  }

  function drawBadge(tile, link, id) {
    var status = itemStatus(id);
    var badge = tile.querySelector('.qmm-badge[data-qmm-id="' + id + '"]');
    if (!badge) {
      badge = document.createElement('button');
      badge.type = 'button';
      badge.className = 'qmm-badge';
      badge.setAttribute('data-qmm', 'badge');
      badge.setAttribute('data-qmm-id', id);
      badge.addEventListener('click', onBadgeClick, true);
      if (getComputedStyle(tile).position === 'static') {
        tile.style.position = 'relative';
      }

      tile.appendChild(badge);
    }

    var label = status === 'installed' ? '✓ Installed' : status === 'queued' ? '– Queued' : 'Add';
    if (badge.getAttribute('data-qmm-status') !== status) {
      badge.setAttribute('data-qmm-status', status);
      badge.textContent = label;
      badge.title = status === 'add' ? 'Add to the QMM queue' : status === 'queued' ? 'Remove from the QMM queue' : 'Installed';
    }

    badge.setAttribute('data-qmm-title', titleFor(tile, link));
    badge.setAttribute('data-qmm-url', link.href);
  }

  function drawTiles() {
    var links = document.querySelectorAll(SELECTORS.itemLinks);
    for (var i = 0; i < links.length; i++) {
      var link = links[i];
      var id = idFrom(link.getAttribute('href'));
      if (!id || isOwn(link)) {
        continue;
      }

      if (!mayChange(link)) {
        waitingForReact = true;
        continue;
      }

      var tile = tileFor(link, id);
      tile.setAttribute('data-qmm-tile', id);
      drawBadge(tile, link, id);
    }
  }

  function detailTitle() {
    var title = text(document.querySelector(SELECTORS.detailTitle));
    if (title) {
      return title;
    }

    var meta = document.querySelector('meta[property="og:title"]');
    var fromMeta = meta ? (meta.getAttribute('content') || '') : document.title;
    return fromMeta.replace(/^Steam (Workshop|Community)\s*::\s*/i, '').trim();
  }

  function drawBanner(id) {
    var status = itemStatus(id);
    var banner = document.getElementById('qmm-banner');
    if (!banner) {
      banner = document.createElement('div');
      banner.id = 'qmm-banner';
      banner.setAttribute('data-qmm', 'banner');
      var label = document.createElement('span');
      label.className = 'qmm-banner-label';
      banner.appendChild(label);
      var button = document.createElement('button');
      button.type = 'button';
      button.className = 'qmm-banner-action';
      button.addEventListener('click', function (event) {
        event.preventDefault();
        var current = banner.getAttribute('data-qmm-status');
        var message = messageFor(current, banner.getAttribute('data-qmm-id'), detailTitle(), location.href);
        if (message) {
          post(message);
        }
      });
      banner.appendChild(button);
      document.body.insertBefore(banner, document.body.firstChild);
    }

    if (banner.getAttribute('data-qmm-status') === status && banner.getAttribute('data-qmm-id') === id) {
      return;
    }

    banner.setAttribute('data-qmm-id', id);
    banner.setAttribute('data-qmm-status', status);
    var labelText = status === 'installed' ? 'QMM: Installed' : status === 'queued' ? 'QMM: Queued' : 'QMM: not installed';
    banner.querySelector('.qmm-banner-label').textContent = labelText;
    var action = banner.querySelector('.qmm-banner-action');
    action.textContent = status === 'queued' ? 'Remove from queue' : 'Add to queue';
    action.style.display = status === 'installed' ? 'none' : '';
  }

  function removeBanner() {
    var banner = document.getElementById('qmm-banner');
    if (banner) {
      banner.parentNode.removeChild(banner);
    }
  }

  function requiredContainer(id) {
    var containers = document.querySelectorAll(SELECTORS.requiredContainers);
    for (var i = 0; i < containers.length; i++) {
      if (containers[i].querySelector(SELECTORS.itemLinks)) {
        return containers[i];
      }
    }

    // Fallback: the heading "Required items", then the nearest ancestor (up to three levels) that holds links to
    // other items. Bounded so a page-wide ancestor with unrelated links ("More from this author") isn't taken.
    var candidates = document.querySelectorAll('div, h1, h2, h3, h4, span');
    for (var j = 0; j < candidates.length; j++) {
      var heading = candidates[j];
      if (heading.children.length > 2 || !SELECTORS.requiredHeading.test(text(heading))) {
        continue;
      }

      var scope = heading.parentElement;
      for (var level = 0; scope && level < 3; level++, scope = scope.parentElement) {
        var links = scope.querySelectorAll(SELECTORS.itemLinks);
        for (var k = 0; k < links.length; k++) {
          var linked = idFrom(links[k].getAttribute('href'));
          if (linked && linked !== id) {
            return scope;
          }
        }
      }
    }

    return null;
  }

  function readRequired(id) {
    var container = requiredContainer(id);
    var required = [];
    var seen = {};
    if (container) {
      var links = container.querySelectorAll(SELECTORS.itemLinks);
      for (var i = 0; i < links.length; i++) {
        var linked = idFrom(links[i].getAttribute('href'));
        if (linked && linked !== id && !seen[linked]) {
          seen[linked] = true;
          required.push({ id: linked, title: text(links[i]) });
        }
      }
    }

    return required;
  }

  function reportRequired(id) {
    var required = readRequired(id);
    var key = id + ':' + required.map(function (item) { return item.id; }).join(',');
    if (key === lastRequired) {
      return;
    }

    lastRequired = key;
    post({ type: 'required', id: id, url: location.href, required: required });
  }

  function draw() {
    if (drawing || !document.body) {
      return;
    }

    drawing = true;
    waitingForReact = false;
    try {
      ensureStyle();
      var mode = pageMode();
      if (mode === 'detail') {
        var id = idFrom(location.search);
        if (mayChange(document.body.firstElementChild || document.body)) {
          drawBanner(id);
        } else {
          waitingForReact = true;
        }

        reportRequired(id);
      } else {
        removeBanner();
        if (mode === 'browse' || mode === 'hub') {
          drawTiles();
        }
      }
    } catch (e) {
      // A broken selector must never break the page.
    } finally {
      if (observer) {
        // Drop the mutations this draw caused, so it doesn't trigger itself.
        observer.takeRecords();
      }

      drawing = false;
    }

    // Hydration changes no nodes, so the observer doesn't see it: look again shortly.
    if (waitingForReact) {
      schedule();
    }
  }

  function schedule() {
    if (timer) {
      clearTimeout(timer);
    }

    timer = setTimeout(function () {
      timer = null;
      draw();
    }, DEBOUNCE_MS);
  }

  function onMutations(records) {
    if (drawing) {
      return;
    }

    for (var i = 0; i < records.length; i++) {
      var record = records[i];
      if (isOwn(record.target)) {
        continue;
      }

      var nodes = Array.prototype.slice.call(record.addedNodes).concat(Array.prototype.slice.call(record.removedNodes));
      for (var j = 0; j < nodes.length; j++) {
        if (!isOwn(nodes[j])) {
          schedule();
          return;
        }
      }
    }
  }

  function checkTiles() {
    var mode = pageMode();
    if (noTilesReported || (mode !== 'browse' && mode !== 'hub')) {
      return;
    }

    if (waitingForReact) {
      setTimeout(checkTiles, NO_TILES_AFTER_MS);
      return;
    }

    if (!document.querySelector('[data-qmm-tile]')) {
      noTilesReported = true;
      post({ type: 'notiles', url: location.href });
    }
  }

  function setState(next) {
    var value = typeof next === 'string' ? JSON.parse(next) : (next || {});
    var installed = {};
    var queued = {};
    (value.installed || []).forEach(function (id) { installed[String(id)] = true; });
    (value.queued || []).forEach(function (id) { queued[String(id)] = true; });
    state = { installed: installed, queued: queued };
    draw();
  }

  window.qmmSetState = setState;
  window.__qmmWorkshop = {
    refresh: function () {
      lastRequired = null;
      draw();
      setTimeout(checkTiles, NO_TILES_AFTER_MS);
    }
  };

  function start() {
    draw();
    observer = new MutationObserver(onMutations);
    observer.observe(document.body, { childList: true, subtree: true });
    setTimeout(checkTiles, NO_TILES_AFTER_MS);
  }

  if (document.body) {
    start();
  } else {
    document.addEventListener('DOMContentLoaded', start);
  }
})();
