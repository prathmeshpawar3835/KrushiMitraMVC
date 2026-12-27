(function () {
  var box = document.getElementById('push'); if (!box) return;
  var on = document.getElementById('pushOn'), off = document.getElementById('pushOff'), test = document.getElementById('pushTest'), msg = document.getElementById('pushMsg');
  var token = box.querySelector('input[name=__RequestVerificationToken]').value;
  if (!('serviceWorker' in navigator) || !('PushManager' in window) || !('Notification' in window)) { on.disabled = true; msg.textContent = box.dataset.unsupported; return; }
  function post(url, body) { return fetch(url, { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token }, body: body ? JSON.stringify(body) : null }); }
  function bytes(s) { var b = atob((s + '==='.slice((s.length + 3) % 4)).replace(/-/g, '+').replace(/_/g, '/')); return Uint8Array.from(b, function (c) { return c.charCodeAt(0); }); }
  function device(s) { var j = s.toJSON(); return { endpoint: j.endpoint, p256dh: j.keys.p256dh, auth: j.keys.auth }; }
  function show(active) { on.hidden = active; off.hidden = test.hidden = !active; if (active) msg.textContent = box.dataset.on; }
  async function current() { var reg = await navigator.serviceWorker.ready; return reg.pushManager.getSubscription(); }

  current().then(function (s) { show(!!s && Notification.permission === 'granted'); }).catch(function () {});
  on.addEventListener('click', async function () {
    msg.textContent = '';
    try {
      if (await Notification.requestPermission() !== 'granted') { msg.textContent = box.dataset.blocked; return; }
      var key = (await (await fetch('/Push/Key', { credentials: 'same-origin' })).json()).publicKey;
      var reg = await navigator.serviceWorker.ready;
      var s = await reg.pushManager.getSubscription() || await reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: bytes(key) });
      if (!(await post('/Push/Subscribe', device(s))).ok) throw new Error('subscribe');
      location.reload();
    } catch (e) { msg.textContent = box.dataset.failed; }
  });
  off.addEventListener('click', async function () {
    var s = await current(); if (s) { await post('/Push/Unsubscribe', device(s)); await s.unsubscribe(); }
    location.reload();
  });
  test.addEventListener('click', async function () {
    var s = await current(); if (s) await post('/Push/Subscribe', device(s)); // re-link in case the row was dropped
    var r = await post('/Push/Test'); msg.textContent = r.ok ? (await r.json()).message : box.dataset.failed;
  });
})();
