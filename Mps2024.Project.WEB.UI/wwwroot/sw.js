/*
  Marvel Pilates Studio - service worker (PWA)

  Kurallar:
  - Sayfalar (HTML) önbelleğe ALINMAZ: her zaman internetten gelir. Böylece ileride
    müşteri paneli gibi kişisel sayfalar telefonda saklanmaz. İnternet yoksa
    /offline.html gösterilir.
  - CSS, JS, resim ve yazı tipleri önbellekten hızlıca verilir, arka planda yenilenir.
  - Yönetici paneli (/Admin), giriş/çıkış ve form gönderimleri (POST) hiç karışmaz.

  Bu dosyada bir şey değiştirince SURUM'ü bir artırın; eski önbellek silinir.
*/
const SURUM = 'mp-v1';
const SABIT = SURUM + '-sabit';
const DOSYALAR = SURUM + '-dosyalar';
const CEVRIMDISI = '/offline.html';

// Kurulurken çevrimdışı sayfası ve onun kullandığı dosyalar indirilir
const ONCEDEN = [
  CEVRIMDISI,
  '/img/pwa/icon-192.png',
  '/img/logo.png',
  '/img/logo-dark.png'
];

self.addEventListener('install', function (e) {
  e.waitUntil(
    caches.open(SABIT)
      .then(function (c) { return c.addAll(ONCEDEN); })
      .then(function () { return self.skipWaiting(); })
  );
});

self.addEventListener('activate', function (e) {
  e.waitUntil(
    caches.keys()
      .then(function (adlar) {
        return Promise.all(adlar
          .filter(function (ad) { return ad.indexOf(SURUM + '-') !== 0; })
          .map(function (ad) { return caches.delete(ad); }));
      })
      .then(function () { return self.clients.claim(); })
  );
});

function dokunma(url) {
  var yol = url.pathname.toLowerCase();
  return yol.indexOf('/admin') === 0
    || yol.indexOf('/giris-yap') === 0
    || yol.indexOf('/cikis-yap') === 0
    || yol.indexOf('/yetki-kontrol') === 0;
}

function dosyaMi(url) {
  if (url.origin === self.location.origin) {
    return /\.(css|js|png|jpe?g|gif|webp|svg|ico|woff2?|ttf)$/i.test(url.pathname);
  }
  // Google yazı tipleri (Jost)
  return url.hostname === 'fonts.googleapis.com' || url.hostname === 'fonts.gstatic.com';
}

self.addEventListener('fetch', function (e) {
  var istek = e.request;
  if (istek.method !== 'GET') return;

  var url = new URL(istek.url);
  if (url.origin === self.location.origin && dokunma(url)) return;

  // Sayfa açılışı: internetten; internet yoksa çevrimdışı sayfası
  if (istek.mode === 'navigate') {
    e.respondWith(
      fetch(istek).catch(function () {
        return caches.match(CEVRIMDISI);
      })
    );
    return;
  }

  // CSS/JS/resim/yazı tipi: önbellekten hemen ver, arka planda yenile
  if (dosyaMi(url)) {
    e.respondWith(
      caches.open(DOSYALAR).then(function (c) {
        return c.match(istek).then(function (onbellekte) {
          var ag = fetch(istek).then(function (cevap) {
            if (cevap && (cevap.ok || cevap.type === 'opaque')) {
              c.put(istek, cevap.clone());
            }
            return cevap;
          }).catch(function () { return onbellekte; });
          if (onbellekte) {
            e.waitUntil(ag);
            return onbellekte;
          }
          return ag;
        });
      })
    );
  }
  // Diğer her şey (Google Tag Manager, harita vb.) tarayıcının normal davranışıyla gider
});
