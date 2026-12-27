(function () {
  var root = document.documentElement;
  var key = root.dataset.user ? 'km-theme:' + root.dataset.user : null;
  var saved = key && localStorage.getItem(key);
  // show or hide a password while typing it
  document.querySelectorAll('[data-eye]').forEach(function (b) { b.addEventListener('click', function () { var f = document.getElementById(b.dataset.eye); f.type = f.type === 'password' ? 'text' : 'password'; }); });
  var own = root.getAttribute('data-theme');
  function mode(m) { root.setAttribute('data-theme', m); if (root.hasAttribute('data-custom')) root.toggleAttribute('data-flip', m !== own); }
  if (saved) mode(saved);
  var tb = document.getElementById('themeBtn');
  if (tb) tb.addEventListener('click', function () {
    var n = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    mode(n); if (key) localStorage.setItem(key, n);
  });
  var mb = document.getElementById("menuBtn"), side = document.getElementById("side"), scrim = document.getElementById("scrim"), more = document.getElementById("moreBtn");
  function drawer(open) {
    if (!side) return;
    side.classList.toggle("open", open); if (scrim) scrim.hidden = !open; if (mb) mb.setAttribute("aria-expanded", open);
    if (open) { var first = side.querySelector("a"); if (first) first.focus(); }
  }
  [mb, more].forEach(function (b) { if (b) b.addEventListener("click", function () { drawer(!side.classList.contains("open")); }); });
  if (scrim) scrim.addEventListener("click", function () { drawer(false); });
  document.addEventListener("keydown", function (e) { if (e.key === "Escape" && side && side.classList.contains("open")) { drawer(false); if (mb) mb.focus(); } });
  // menu groups: in a side menu the current one starts open; across the top they are drop-downs, one at a time
  var groups = document.querySelectorAll('.navgrp');
  function across() { return root.getAttribute('data-menu') === 'top' && window.matchMedia('(min-width:861px)').matches; }
  if (!across()) groups.forEach(function (g) { if (g.hasAttribute('data-open')) g.open = true; });
  document.addEventListener('click', function (e) {
    if (!across()) return;
    groups.forEach(function (g) { if (!g.contains(e.target)) g.open = false; });
  });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && across()) groups.forEach(function (g) { g.open = false; }); });
  // bar heights from data-pct (CSP forbids inline styles on script, so set via JS)
  setTimeout(function () { document.querySelectorAll('[data-pct]').forEach(function (e) { e.style[e.dataset.dim || 'height'] = e.dataset.pct + '%'; }); }, 80);
  // animated counters (skipped when reduced motion requested)
  var reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  document.querySelectorAll('[data-count]').forEach(function (e) {
    var to = parseFloat(e.dataset.count), pre = e.dataset.prefix || '';
    if (reduce || isNaN(to)) return;
    var t0 = performance.now();
    (function step(t) { var p = Math.min(1, (t - t0) / 600); e.textContent = pre + Math.round(to * p).toLocaleString('en-IN'); if (p < 1) requestAnimationFrame(step); })(t0);
  });

  // ---- PWA + offline queue (IndexedDB) ----
  if ('serviceWorker' in navigator) navigator.serviceWorker.register('/sw.js').catch(function () {});
  var bar = document.getElementById('syncBar');
  var DB = 'km-offline', ST = 'queue';
  function open() { return new Promise(function (res, rej) { var r = indexedDB.open(DB, 1); r.onupgradeneeded = function () { r.result.createObjectStore(ST, { keyPath: 'requestId' }); }; r.onsuccess = function () { res(r.result); }; r.onerror = rej; }); }
  function all(db) { return new Promise(function (res) { var q = db.transaction(ST).objectStore(ST).getAll(); q.onsuccess = function () { res(q.result); }; }); }
  function del(db, id) { return new Promise(function (res) { var t = db.transaction(ST, 'readwrite'); t.objectStore(ST).delete(id); t.oncomplete = res; }); }
  function put(db, v) { return new Promise(function (res) { var t = db.transaction(ST, 'readwrite'); t.objectStore(ST).put(v); t.oncomplete = res; }); }
  function token() { var t = document.querySelector('input[name=__RequestVerificationToken]'); return t ? t.value : ''; }
  async function refresh() {
    if (!bar || !window.indexedDB) return;
    var db = await open(), items = await all(db);
    bar.hidden = items.length === 0 && navigator.onLine;
    bar.textContent = (navigator.onLine ? '' : '⚠ ' + bar.dataset.offline + '. ') + (items.length ? items.length + ' ' + bar.dataset.waiting : bar.dataset.limited);
  }
  async function sync() {
    if (!navigator.onLine || !window.indexedDB) return;
    var db = await open(), items = await all(db);
    for (var i = 0; i < items.length; i++) {
      try {
        var r = await fetch('/api/sync/expense', { method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': items[i].token }, body: JSON.stringify(items[i].payload), credentials: 'same-origin' });
        if (r.ok || r.status === 409 || r.status === 400) await del(db, items[i].requestId); // server is idempotent; 4xx will never succeed
      } catch (e) { break; }
    }
    refresh();
  }
  window.addEventListener('online', sync); window.addEventListener('offline', refresh);
  // Offline-capable quick expense form
  var qf = document.getElementById('offlineExpense');
  if (qf) qf.addEventListener('submit', async function (ev) {
    if (navigator.onLine) return; // normal post
    var type = qf.querySelector('[name=Type]:checked') || qf.querySelector('select[name=Type]');
    if (type && type.value !== 'Expense' && type.value !== '1') return; // only expenses can wait offline
    ev.preventDefault();
    var fd = new FormData(qf), id = (crypto.randomUUID ? crypto.randomUUID() : String(Date.now()) + Math.random());
    var payload = { clientRequestId: id, date: fd.get('Date'), category: parseInt(fd.get('Category')), amount: parseFloat(fd.get('Amount')), paidAmount: parseFloat(fd.get('PaidAmount') || fd.get('Amount')), description: fd.get('Description') };
    await put(await open(), { requestId: id, payload: payload, token: token() });
    var t = document.getElementById('toast'); if (t) { t.textContent = '✔ ' + (bar ? bar.dataset.saved : ''); t.hidden = false; setTimeout(function () { t.hidden = true; }, 2500); }
    qf.reset(); refresh();
  });
  var t = document.getElementById('toast'); if (t && t.dataset.msg) { t.hidden = false; setTimeout(function () { t.hidden = true; }, 2500); }
  refresh(); sync();
})();

document.querySelectorAll('[data-print]').forEach(function (b) { b.addEventListener('click', function () { window.print(); }); });

// on a phone each table row is shown as a card, so every cell needs its column's name beside it
(function () {
  document.querySelectorAll('#main table').forEach(function (t) {
    var heads = t.querySelectorAll('thead th');
    if (!heads.length) heads = t.querySelectorAll('tr:first-child > th');
    if (heads.length < 3) return;
    var names = Array.prototype.map.call(heads, function (h) { return h.textContent.trim(); });
    t.classList.add('stack');
    t.querySelectorAll('tr').forEach(function (r) {
      if (r.querySelector('th') && !r.querySelector('td')) { r.classList.add('headrow'); return; }
      var col = 0;
      Array.prototype.forEach.call(r.children, function (c) {
        if (c.colSpan === 1 && names[col]) c.setAttribute('data-label', names[col]);
        col += c.colSpan;
      });
    });
  });
})();
