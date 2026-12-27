// Chime and pop-up for every new notification while the app is open. With the app closed, the phone plays its own sound.
(function () {
  var user = document.currentScript.dataset.user, seenKey = 'km-seen:' + user, offKey = 'km-sound-off:' + user;
  var me = document.currentScript, pendKey = 'km-chime:' + user;
  var Audio = window.AudioContext || window.webkitAudioContext, ctx = Audio ? new Audio() : null, waiting = false;
  function tone() {
    [880, 1175].forEach(function (f, i) {
      var o = ctx.createOscillator(), g = ctx.createGain(), t = ctx.currentTime + i * 0.18;
      o.frequency.value = f;
      g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.5, t + 0.02); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.4);
      o.connect(g); g.connect(ctx.destination); o.start(t); o.stop(t + 0.45);
    });
  }
  function chime() {
    if (!ctx || localStorage.getItem(offKey)) return;
    if (ctx.state === 'running') { sessionStorage.removeItem(pendKey); tone(); return; }
    // browsers allow sound only after the page has been touched: remember it, even across pages, and say so
    waiting = true; sessionStorage.setItem(pendKey, '1'); hint();
    ctx.resume().then(play);
  }
  function play() { if (waiting && ctx.state === 'running') { waiting = false; var h = document.getElementById('kmSoundHint'); if (h) h.remove(); chime(); } }
  function hint() {
    if (document.getElementById('kmSoundHint') || !me.dataset.tap) return;
    var b = document.createElement('button'); b.type = 'button'; b.id = 'kmSoundHint'; b.className = 'btn soundhint'; b.textContent = me.dataset.tap;
    document.body.appendChild(b);
  }
  function unlock() { if (ctx && ctx.state !== 'running') ctx.resume().then(play); }
  document.addEventListener('pointerdown', unlock); document.addEventListener('keydown', unlock);

  function popup(n) {
    var box = document.getElementById('kmToasts');
    if (!box) { box = document.createElement('div'); box.id = 'kmToasts'; box.className = 'toasts'; box.setAttribute('aria-live', 'polite'); document.body.appendChild(box); }
    var a = document.createElement('a'), b = document.createElement('b'), d = document.createElement('div');
    a.href = '/Notifications'; a.className = 'alert'; b.textContent = n.title; d.textContent = n.body;
    var w = document.createElement('div'); w.appendChild(b); w.appendChild(d); a.appendChild(w); box.appendChild(a);
    setTimeout(function () { a.remove(); }, 8000);
  }
  // the number on the bell. Someone who may only look cannot mark rows read for everyone, so for them it is kept in this browser.
  var bell = document.querySelector('[data-bell]'), readKey = 'km-read:' + user, canEdit = me.dataset.edit === '1';
  function count(n) {
    if (!bell) return;
    var b = bell.querySelector('b'); b.textContent = n > 99 ? '99+' : String(n); b.hidden = !n;
    bell.setAttribute('aria-label', bell.title + (n ? ' (' + n + ')' : ''));
  }
  // opening the notifications page is reading them
  async function seen(newest) {
    if (!document.querySelector('[data-seen]')) return;
    if (!canEdit) { localStorage.setItem(readKey, String(newest)); count(0); return; }
    var token = document.querySelector('input[name=__RequestVerificationToken]'); if (!token) return;
    var r = await fetch('/Notifications/MarkRead', { method: 'POST', credentials: 'same-origin', redirect: 'manual', headers: { RequestVerificationToken: token.value } });
    if (r.type === 'opaqueredirect' || r.ok) count(0);
  }
  async function check() {
    try {
      var r = await fetch('/Notifications/Latest', { credentials: 'same-origin' });
      if (!r.ok || r.redirected) return;
      var list = await r.json(), saved = localStorage.getItem(seenKey);
      var readAt = Number(localStorage.getItem(readKey)) || 0;
      count(canEdit ? Number(r.headers.get('X-Unread')) || 0 : list.filter(function (n) { return n.at > readAt; }).length);
      var fresh = saved === null ? [] : list.filter(function (n) { return n.at > Number(saved); });
      localStorage.setItem(seenKey, String(Math.max(Number(saved) || 0, list.length ? list[0].at : 0)));
      if (fresh.length) { fresh.slice(0, 3).reverse().forEach(popup); chime(); }
      return list.length ? list[0].at : 0;
    } catch (e) { /* offline: try again next time */ }
  }
  if (sessionStorage.getItem(pendKey)) chime();

  // the sender hears it too, when the page comes back without an error
  document.addEventListener('submit', function (e) {
    var to = (e.submitter && e.submitter.getAttribute('formaction')) || e.target.getAttribute('action') || location.pathname;
    if (e.target.method === 'post' && !e.defaultPrevented && /send|message|remind|notify|chat/i.test(to)) sessionStorage.setItem(pendKey + ':sent', '1');
  });
  if (sessionStorage.getItem(pendKey + ':sent')) { sessionStorage.removeItem(pendKey + ':sent'); if (!document.querySelector('#main .alert.err, #main .field-validation-error, #main .validation-summary-errors')) chime(); }

  check().then(function (newest) { if (newest !== undefined) return seen(newest); }).catch(function () { });
  setInterval(check, 15000);
  document.addEventListener('visibilitychange', function () { if (!document.hidden) check(); });
  if ('serviceWorker' in navigator) navigator.serviceWorker.addEventListener('message', function (e) { if (e.data && e.data.km === 'push') check(); });

  var toggle = document.querySelector('[data-sound-toggle]'), test = document.querySelector('[data-sound-test]');
  function label() { toggle.textContent = localStorage.getItem(offKey) ? toggle.dataset.off : toggle.dataset.on; }
  if (toggle) { label(); toggle.addEventListener('click', function () { if (localStorage.getItem(offKey)) { localStorage.removeItem(offKey); unlock(); } else localStorage.setItem(offKey, '1'); label(); }); }
  if (test) test.addEventListener('click', function () { if (ctx) ctx.resume().then(tone); });
})();
