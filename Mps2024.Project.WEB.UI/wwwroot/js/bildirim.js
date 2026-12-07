/*
  Telefon bildirimleri (Web Push) aç/kapat kutusu. Hesabım ve panel anasayfasında kullanılır.
  Kutu: <div data-push-kutu data-vapid="..."> içinde [data-push-durum], [data-push-ac], [data-push-kapat], [data-push-deneme]
  ve bir __RequestVerificationToken alanı.
*/
(function () {
  var kutular = document.querySelectorAll('[data-push-kutu]');
  if (!kutular.length) return;

  function b64ToBytes(b64) {
    var pad = '='.repeat((4 - b64.length % 4) % 4);
    var s = atob((b64 + pad).replace(/-/g, '+').replace(/_/g, '/'));
    var a = new Uint8Array(s.length);
    for (var i = 0; i < s.length; i++) a[i] = s.charCodeAt(i);
    return a;
  }

  function iosMu() {
    return /iphone|ipad|ipod/i.test(navigator.userAgent);
  }

  function uygulamaModu() {
    return window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true;
  }

  kutular.forEach(function (kutu) {
    var durum = kutu.querySelector('[data-push-durum]');
    var ac = kutu.querySelector('[data-push-ac]');
    var kapat = kutu.querySelector('[data-push-kapat]');
    var deneme = kutu.querySelector('[data-push-deneme]');
    var vapid = kutu.getAttribute('data-vapid') || '';
    var tokenAlan = kutu.querySelector('input[name="__RequestVerificationToken"]');

    function yaz(metin) { if (durum) durum.textContent = metin; }
    function goster(el, evet) { if (el) el.hidden = !evet; }

    function gonder(adres, veri) {
      return fetch(adres, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': tokenAlan ? tokenAlan.value : '' },
        body: JSON.stringify(veri || {}),
        credentials: 'same-origin'
      }).then(function (r) {
        return r.json().catch(function () { return {}; }).then(function (j) {
          if (!r.ok) throw new Error(j.hata || 'İşlem yapılamadı.');
          return j;
        });
      });
    }

    if (!vapid) { yaz('Telefon bildirimleri henüz ayarlanmadı.'); return; }

    if (!('serviceWorker' in navigator) || !('PushManager' in window) || !('Notification' in window)) {
      yaz(iosMu() && !uygulamaModu()
        ? 'iPhone\'da bildirim için önce Safari\'de Paylaş > "Ana Ekrana Ekle" ile siteyi telefonunuza ekleyin, sonra ana ekrandaki simgeden açıp buradan bildirimleri açın.'
        : 'Bu tarayıcı telefon bildirimlerini desteklemiyor.');
      return;
    }

    var kayit = navigator.serviceWorker.register('/sw.js').then(function () { return navigator.serviceWorker.ready; });

    function guncelle() {
      return kayit.then(function (reg) { return reg.pushManager.getSubscription(); }).then(function (sub) {
        if (Notification.permission === 'denied') {
          yaz('Bildirim izni bu tarayıcıda kapalı. Açmak için tarayıcının site ayarlarından bildirimlere izin verin.');
          goster(ac, false); goster(kapat, false); goster(deneme, false);
          return;
        }
        if (sub) {
          yaz('Bu cihazda bildirimler açık.');
          goster(ac, false); goster(kapat, true); goster(deneme, true);
          // Sunucudaki kaydı tazele (başka hesapla açılmış olabilir)
          gonder('/bildirim/abone', sub.toJSON()).catch(function () { });
        } else {
          yaz('Bu cihazda bildirimler kapalı.');
          goster(ac, true); goster(kapat, false); goster(deneme, false);
        }
      }).catch(function () { yaz('Bildirim durumu okunamadı.'); });
    }

    if (ac) ac.addEventListener('click', function () {
      ac.disabled = true;
      Notification.requestPermission().then(function (izin) {
        if (izin !== 'granted') throw new Error('Bildirim izni verilmedi.');
        return kayit;
      }).then(function (reg) {
        return reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: b64ToBytes(vapid) });
      }).then(function (sub) {
        return gonder('/bildirim/abone', sub.toJSON());
      }).then(guncelle).catch(function (h) {
        yaz(h && h.message ? h.message : 'Bildirimler açılamadı.');
      }).finally(function () { ac.disabled = false; });
    });

    if (kapat) kapat.addEventListener('click', function () {
      kapat.disabled = true;
      kayit.then(function (reg) { return reg.pushManager.getSubscription(); }).then(function (sub) {
        if (!sub) return;
        return gonder('/bildirim/iptal', { endpoint: sub.endpoint }).then(function () { return sub.unsubscribe(); });
      }).then(guncelle).catch(function (h) {
        yaz(h && h.message ? h.message : 'Kapatılamadı.');
      }).finally(function () { kapat.disabled = false; });
    });

    if (deneme) deneme.addEventListener('click', function () {
      deneme.disabled = true;
      gonder('/bildirim/deneme').then(function (j) { yaz(j.mesaj); })
        .catch(function (h) { yaz(h.message); })
        .finally(function () { deneme.disabled = false; });
    });

    guncelle();
  });
})();
