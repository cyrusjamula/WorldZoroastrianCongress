const cacheName = 'wzc-public-' + VERSION;
const allowed = new Set(FILES);
self.addEventListener('install', event => event.waitUntil((async () => {
  const cache = await caches.open(cacheName);
  await cache.addAll(FILES.map(url => new Request(url, {cache:'reload', credentials:'omit'})));
})()));
self.addEventListener('message', event => {
  if (event.data === 'apply') event.waitUntil(self.skipWaiting());
});
self.addEventListener('activate', event => event.waitUntil((async () => {
  for (const key of await caches.keys()) {
    if (key.startsWith('wzc-public-') && key !== cacheName) await caches.delete(key);
  }
  await self.clients.claim();
})()));
self.addEventListener('fetch', event => {
  const request = event.request;
  const url = new URL(request.url);
  if (request.method !== 'GET' || url.origin !== location.origin || url.search ||
      request.headers.has('authorization') || !allowed.has(url.pathname)) return;
  event.respondWith((async () => {
    const cached = await caches.match(url.href, {cacheName});
    return cached || fetch(request);
  })());
});
