self.importScripts('./service-worker-assets.js');

const cachePrefix = 'llanpharm-till-assets-';
const cacheName = cachePrefix + self.assetsManifest.version;
const baseUrl = new URL('./', self.location.href);
const allowed = /\.(dll|wasm|html|js|json|css|woff2?|png|jpe?g|gif|ico|svg|blat|dat|webmanifest)$/;
const resources = self.assetsManifest.assets
    .filter(asset => allowed.test(asset.url) && !/service-worker\.js$/.test(asset.url));
const resourceUrls = new Set(resources.map(asset => new URL(asset.url, baseUrl).href));
const indexUrl = new URL('index.html', baseUrl).href;

self.addEventListener('install', event => {
    event.waitUntil((async () => {
        const cache = await caches.open(cacheName);
        await cache.addAll(resources.map(asset => new Request(new URL(asset.url, baseUrl), {
            integrity: asset.hash,
            cache: 'no-cache'
        })));
    })());
});

// Do not skip waiting or reload clients: a new release must not interrupt a local transaction.
self.addEventListener('activate', event => {
    event.waitUntil((async () => {
        const names = await caches.keys();
        await Promise.all(names
            .filter(name => name.startsWith(cachePrefix) && name !== cacheName)
            .map(name => caches.delete(name)));
    })());
});

self.addEventListener('fetch', event => {
    const request = event.request;
    const url = new URL(request.url);
    const relative = url.pathname.slice(baseUrl.pathname.length);
    if (request.method !== 'GET' || url.origin !== baseUrl.origin
        || !url.pathname.startsWith(baseUrl.pathname)
        || /^api(?:\/|$)/i.test(relative) || request.headers.has('Authorization')) {
        return;
    }

    // Only published static assets and the app shell are cached. API and patient data never enter this cache.
    if (request.mode !== 'navigate' && !resourceUrls.has(url.href)) {
        return;
    }

    event.respondWith((async () => {
        const cache = await caches.open(cacheName);
        const key = request.mode === 'navigate' && !resourceUrls.has(url.href) ? indexUrl : request;
        return await cache.match(key) || fetch(request);
    })());
});
