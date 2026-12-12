// qmm-workshop-script: 5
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
//   {type:"add", id, url}             the user clicked "Add" on a tile or "Add to queue" on the banner
//   {type:"remove", id, url}          the user clicked "– Queued" (takes the item off the queue)
//   {type:"required", id, url, required:[{id, title}]}   the detail page's "Required items"
//   {type:"notiles", url}             a browse or hub page shows no item tiles (selectors broken?)
//   {type:"error", url, error}        a draw failed (QMM logs it); posted once per address and error
// QMM calls window.qmmSetState({installed:[ids], queued:[ids]}) after each navigation and each queue or library change.
(function () {
  'use strict';

  // Safe to run more than once: a second run in the same document only redraws (the address may have changed).
  if (window.__qmmWorkshop) {
    window.__qmmWorkshop.refresh();
    return;
  }

  var SELECTORS = {
    // Candidate item links; itemIdOf decides which are links to an item and to which.
    itemLinks: 'a[href*="filedetails" i]',
    // Tile containers of Steam's older browse page. The React browse page and hub (2026-11-29) have hashed class
    // names, so there the tile is the largest ancestor that links to this item only.
    tiles: ['.workshopItem', '[data-publishedfileid]'],
    // Steam's purchase and subscribe buttons, and the global header's "Install Steam" button. Hidden, not removed,
    // so the hiding survives re-renders.
    hidden: [
      '.general_btn.subscribe',
      '.subscribeCollection',
      '.game_area_purchase_game',
      '#SubscribeItemBtn',
      '.header_installsteam_btn'
    ],
    // Steam's cookie banner. On the React pages its buttons can't work: their handler posts to
    // store.steampowered.com, which the page's own Content-Security-Policy (connect-src) blocks, so the handler fails
    // before it closes the banner (seen 2026-12-04). Hidden instead; no choice is sent, so optional cookies stay off,
    // as with "Reject all". Each selector gets a rule of its own, so one an engine doesn't know (:has) can't void the
    // others.
    cookieBanner: [
      'dialog:has(a[href*="/account/cookiepreferences"])',
      '#cookiePrefPopup'
    ],
    // "Required items" on detail pages. The containers are tried first; the heading text is the fallback.
    requiredContainers: '#RequiredItems, .requiredItemsContainer, .requiredItems',
    requiredHeading: /^required items$/i
  };

  // An item address, the rule QMM's IWorkshopUrls applies to the page it shows: the path is /sharedfiles/filedetails or
  // /workshop/filedetails (any case, slashes around it ignored), and the first "id" query parameter (name in any case,
  // name and value unescaped) is 6 to 12 digits. A later "id" parameter doesn't count.
  var DETAIL_PATHS = ['sharedfiles/filedetails', 'workshop/filedetails'];
  var PAGE_ID = /^\d{6,12}$/;
  // What each status shows on a tile's badge and on a detail page's banner. An installed item has no banner action.
  var LABELS = {
    add: { badge: 'Add', badgeTip: 'Add to the QMM queue', banner: 'QMM: not installed', action: 'Add to queue' },
    queued: { badge: '– Queued', badgeTip: 'Remove from the QMM queue', banner: 'QMM: Queued', action: 'Remove from queue' },
    installed: { badge: '✓ Installed', badgeTip: 'Installed', banner: 'QMM: Installed', action: null }
  };
  var HIDE_RULE = ' { display: none !important; }\n';
  var DEBOUNCE_MS = 500;
  var NO_TILES_AFTER_MS = 5000;
  // Redraws in a row caused only by the page removing QMM's nodes, per address: a page that keeps removing them
  // doesn't get a redraw every DEBOUNCE_MS without end.
  var MAX_OWN_REMOVAL_REDRAWS = 3;

  var state = { installed: {}, queued: {} };
  var drawing = false;
  var timer = null;
  var observer = null;
  // The address the 'notiles' message was posted for: once per page, also across History API page changes.
  var noTilesReportedFor = null;
  // The address of the last draw of tiles, if it found any (null if it found none). Only the last draw counts: the draw
  // right after a History API change can still find the previous page's tiles, and marks on elements could be left
  // from that page too.
  var tilesFoundFor = null;
  var lastRequired = null;
  var ownRemovalRedraws = 0;
  var ownRemovalRedrawsFor = null;
  // The address and text of the last error posted, so a draw that keeps failing doesn't flood the log.
  var errorReportedFor = null;

  function post(message) {
    try {
      invokeCSharpAction(JSON.stringify(message));
    } catch (e) {
      // No bridge (for example a plain browser): nothing to tell.
    }
  }

  function unescapePart(part) {
    try {
      return decodeURIComponent(part);
    } catch (e) {
      return part;
    }
  }

  // The item ID of an item address (see DETAIL_PATHS), or null.
  function itemIdOf(href) {
    var url;
    try {
      url = new URL(href, location.href);
    } catch (e) {
      return null;
    }

    if (DETAIL_PATHS.indexOf(url.pathname.replace(/^\/+|\/+$/g, '').toLowerCase()) < 0) {
      return null;
    }

    var pairs = url.search.replace(/^\?/, '').split('&');
    for (var i = 0; i < pairs.length; i++) {
      if (!pairs[i]) {
        continue;
      }

      var equals = pairs[i].indexOf('=');
      if (/^id$/i.test(unescapePart(equals < 0 ? pairs[i] : pairs[i].slice(0, equals)))) {
        var value = equals < 0 ? '' : unescapePart(pairs[i].slice(equals + 1));
        return PAGE_ID.test(value) ? value : null;
      }
    }

    return null;
  }

  // The links to an item under root, each with its item's ID.
  function itemLinksIn(root) {
    var links = root.querySelectorAll(SELECTORS.itemLinks);
    var found = [];
    for (var i = 0; i < links.length; i++) {
      var id = itemIdOf(links[i].href);
      if (id) {
        found.push({ link: links[i], id: id });
      }
    }

    return found;
  }

  function pageMode() {
    var path = location.pathname.toLowerCase();
    if (itemIdOf(location.href)) {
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

  function ensureStyle() {
    if (document.getElementById('qmm-style')) {
      return;
    }

    var style = document.createElement('style');
    style.id = 'qmm-style';
    style.setAttribute('data-qmm', 'style');
    style.textContent =
      SELECTORS.hidden.join(',\n') + HIDE_RULE +
      SELECTORS.cookieBanner.map(function (selector) { return selector + HIDE_RULE; }).join('') +
      '.qmm-badge { position: absolute; top: 4px; right: 4px; z-index: 50; padding: 2px 8px; border-radius: 3px;' +
      ' font: bold 12px Arial, sans-serif; cursor: pointer; color: #fff; background: #5c7e10; border: 0; }\n' +
      '.qmm-badge[data-qmm-status="installed"] { background: #2a475e; cursor: default; }\n' +
      '.qmm-badge[data-qmm-status="queued"] { background: #b8860b; }\n' +
      '#qmm-banner { position: relative; z-index: 50; display: flex; align-items: center; gap: 12px; padding: 8px 16px;' +
      ' font: 14px Arial, sans-serif; color: #fff; background: #2a475e; }\n' +
      '#qmm-banner button { padding: 4px 12px; font: bold 13px Arial, sans-serif; color: #fff; background: #5c7e10;' +
      ' border: 0; border-radius: 3px; cursor: pointer; }\n' +
      '#qmm-banner[data-qmm-status="queued"] button { background: #b8860b; }\n';
    (document.head || document.documentElement).appendChild(style);
  }

  function messageFor(status, id, url) {
    if (status === 'add') {
      return { type: 'add', id: id, url: url };
    }

    return status === 'queued' ? { type: 'remove', id: id, url: url } : null;
  }

  function onBadgeClick(event) {
    event.preventDefault();
    event.stopPropagation();
    var badge = event.currentTarget;
    var message = messageFor(badge.getAttribute('data-qmm-status'), badge.getAttribute('data-qmm-id'),
      badge.getAttribute('data-qmm-url'));
    if (message) {
      post(message);
    }
  }

  function linksTo(element, id) {
    var links = itemLinksIn(element);
    for (var i = 0; i < links.length; i++) {
      if (links[i].id !== id) {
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
    return itemLinksIn(element).filter(function (item) { return item.id === id; }).length;
  }

  // The badges of other items in the tile: left over when the page reused the tile for this item (list recycling).
  function removeOtherBadges(tile, id) {
    var badges = tile.querySelectorAll('.qmm-badge');
    for (var i = 0; i < badges.length; i++) {
      if (badges[i].getAttribute('data-qmm-id') !== id) {
        badges[i].parentNode.removeChild(badges[i]);
      }
    }
  }

  function drawBadge(tile, link, id) {
    var status = itemStatus(id);
    removeOtherBadges(tile, id);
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

    if (badge.getAttribute('data-qmm-status') !== status) {
      badge.setAttribute('data-qmm-status', status);
      badge.textContent = LABELS[status].badge;
      badge.title = LABELS[status].badgeTip;
    }

    badge.setAttribute('data-qmm-url', link.href);
  }

  // Each tile is drawn once per draw, from the first of its links to the item.
  function drawTiles() {
    tilesFoundFor = null;
    var links = itemLinksIn(document);
    var drawn = [];
    for (var i = 0; i < links.length; i++) {
      var tile = tileFor(links[i].link, links[i].id);
      if (drawn.indexOf(tile) >= 0) {
        continue;
      }

      drawn.push(tile);
      tile.setAttribute('data-qmm-tile', links[i].id);
      drawBadge(tile, links[i].link, links[i].id);
      tilesFoundFor = location.href;
    }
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
        var message = messageFor(current, banner.getAttribute('data-qmm-id'), location.href);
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
    banner.querySelector('.qmm-banner-label').textContent = LABELS[status].banner;
    var action = banner.querySelector('.qmm-banner-action');
    action.textContent = LABELS[status].action || '';
    action.style.display = LABELS[status].action ? '' : 'none';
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
      if (itemLinksIn(containers[i]).length > 0) {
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
        if (!linksTo(scope, id)) {
          return scope;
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
      var links = itemLinksIn(container);
      for (var i = 0; i < links.length; i++) {
        var linked = links[i].id;
        if (linked !== id && !seen[linked]) {
          seen[linked] = true;
          required.push({ id: linked, title: text(links[i].link) });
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
    try {
      ensureStyle();
      var mode = pageMode();
      if (mode === 'detail') {
        var id = itemIdOf(location.href);
        drawBanner(id);
        reportRequired(id);
      } else {
        removeBanner();
        if (mode === 'browse' || mode === 'hub') {
          drawTiles();
        }
      }
    } catch (e) {
      // A broken selector must never break the page, but QMM logs it.
      reportError(e);
    } finally {
      // The mutations queued during the draw: its own are skipped, so it doesn't trigger itself, but Steam's (tiles
      // added meanwhile) still schedule the next draw. Its own nodes removed meanwhile were removed by the draw itself.
      var pending = observer ? observer.takeRecords() : [];
      drawing = false;
      for (var i = 0; i < pending.length; i++) {
        if (changesPage(pending[i])) {
          ownRemovalRedraws = 0;
          schedule();
          break;
        }
      }
    }
  }

  function reportError(error) {
    var description = String((error && error.message) || error);
    var key = location.href + '\n' + description;
    if (key !== errorReportedFor) {
      errorReportedFor = key;
      post({ type: 'error', url: location.href, error: description });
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

  // Whether a mutation added or removed nodes of the page, not only QMM's own, or pointed one of the page's links
  // elsewhere (a recycling list reuses a tile for another item in place).
  function changesPage(record) {
    if (isOwn(record.target)) {
      return false;
    }

    if (record.type === 'attributes') {
      return true;
    }

    var nodes = Array.prototype.slice.call(record.addedNodes).concat(Array.prototype.slice.call(record.removedNodes));
    for (var j = 0; j < nodes.length; j++) {
      if (!isOwn(nodes[j])) {
        return true;
      }
    }

    return false;
  }

  // Whether a mutation removed one of QMM's own nodes (a badge or the banner) from the page.
  function removesOwn(record) {
    if (isOwn(record.target)) {
      return false;
    }

    for (var j = 0; j < record.removedNodes.length; j++) {
      if (isOwn(record.removedNodes[j])) {
        return true;
      }
    }

    return false;
  }

  // Outside a draw, a node QMM added that is now gone was removed by the page (a re-render), so it is drawn again, at
  // most MAX_OWN_REMOVAL_REDRAWS times in a row per address; any change to the page's own nodes starts the count anew.
  function onMutations(records) {
    if (drawing) {
      return;
    }

    var removed = false;
    for (var i = 0; i < records.length; i++) {
      if (changesPage(records[i])) {
        ownRemovalRedraws = 0;
        schedule();
        return;
      }

      removed = removed || removesOwn(records[i]);
    }

    if (removed) {
      scheduleAfterOwnRemoval();
    }
  }

  function scheduleAfterOwnRemoval() {
    if (ownRemovalRedrawsFor !== location.href) {
      ownRemovalRedrawsFor = location.href;
      ownRemovalRedraws = 0;
    }

    if (ownRemovalRedraws < MAX_OWN_REMOVAL_REDRAWS) {
      ownRemovalRedraws++;
      schedule();
    }
  }

  // The check runs for the address it was scheduled on: after a History API change the new address schedules its own,
  // so the previous address's timer doesn't report the new page before its tiles had their time.
  function scheduleTileCheck() {
    var scheduledFor = location.href;
    setTimeout(function () { checkTiles(scheduledFor); }, NO_TILES_AFTER_MS);
  }

  function checkTiles(scheduledFor) {
    var mode = pageMode();
    if (scheduledFor !== location.href || noTilesReportedFor === location.href || (mode !== 'browse' && mode !== 'hub')) {
      return;
    }

    // A draw still waiting for its debounce runs now, so the last draw shows the page as it is.
    if (timer) {
      clearTimeout(timer);
      timer = null;
      draw();
    }

    if (tilesFoundFor !== location.href) {
      noTilesReportedFor = location.href;
      post({ type: 'notiles', url: location.href });
    }
  }

  function setState(next) {
    var value = next || {};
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
      ownRemovalRedraws = 0;
      draw();
      scheduleTileCheck();
    }
  };

  function start() {
    draw();
    observer = new MutationObserver(onMutations);
    observer.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['href'] });
    scheduleTileCheck();
  }

  if (document.body) {
    start();
  } else {
    document.addEventListener('DOMContentLoaded', start);
  }
})();
