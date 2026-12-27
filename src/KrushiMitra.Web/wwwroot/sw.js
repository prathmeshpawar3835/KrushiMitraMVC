const CACHE = 'km-static-v5';
const ASSETS = ['/css/site.css', '/js/site.js', '/js/fx.js', '/icons/lucide.svg', '/fonts/jakarta.woff2', '/fonts/devanagari.woff2', '/img/empty.svg', '/icons/icon.svg', '/manifest.webmanifest', '/offline.html'];
self.addEventListener('install', e => e.waitUntil(caches.open(CACHE).then(c => c.addAll(ASSETS)).then(() => self.skipWaiting())));
self.addEventListener('activate', e => e.waitUntil(caches.keys().then(keys => Promise.all(keys.filter(k => k.startsWith('km-static-') && k !== CACHE).map(k => caches.delete(k)))).then(() => self.clients.claim())));
self.addEventListener('fetch', e => {
  const req = e.request;
  if (req.method !== 'GET') return;
  const url = new URL(req.url);
  if (url.origin !== location.origin) return;
  if (req.mode === 'navigate') {
    // network-first for pages; private data is never put in the cache
    e.respondWith(fetch(req).catch(() => caches.match('/offline.html')));
    return;
  }
  e.respondWith(caches.match(req).then(hit => hit || fetch(req).then(r => { if (r.ok && ASSETS.includes(url.pathname)) { const c = r.clone(); caches.open(CACHE).then(x => x.put(req, c)); } return r; })));
});

// Push notifications: shown by the phone even when the app is closed or the screen is locked.
self.addEventListener('push', e => {
  let d = {};
  try { d = e.data ? e.data.json() : {}; } catch { d = { body: e.data.text() }; }
  // silent:false lets the phone use its own notification sound; open pages are told so they can chime too
  e.waitUntil(Promise.all([
    self.registration.showNotification(d.title || 'KrushiMitra', { body: d.body || '', icon: '/icons/icon.svg', silent: false, vibrate: [200, 100, 200], data: { url: d.url || '/Notifications' } }),
    self.clients.matchAll({ type: 'window' }).then(list => list.forEach(c => c.postMessage({ km: 'push' })))
  ]));
});
self.addEventListener('notificationclick', e => {
  e.notification.close();
  const url = new URL(e.notification.data?.url || '/Notifications', location.origin);
  if (url.origin !== location.origin) return;
  e.waitUntil(self.clients.matchAll({ type: 'window' }).then(list => {
    const open = list.find(c => 'navigate' in c);
    return open ? open.focus().then(c => c.navigate(url.href)) : self.clients.openWindow(url.href);
  }));
});
