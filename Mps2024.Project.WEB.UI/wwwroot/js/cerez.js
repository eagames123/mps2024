/*
  Marvel Pilates Studio - çerez onayı (KVKK)

  - Zorunlu çerezler her zaman açık.
  - Google Tag Manager / Analytics yalnızca "Analitik" onayı verilirse yüklenir.
  - Google Haritalar yalnızca "Harici içerik" onayı verilirse ya da ziyaretçi
    "Haritayı göster" düğmesine basarsa (tek seferlik) yüklenir.
  - Seçim tarayıcıda "mp-cerez" adıyla saklanır; 1 yıl sonra ya da SURUM artınca yeniden sorulur.
  - Metinler değişirse SURUM'ü bir artırın (herkese yeniden sorulur).
*/
(function () {
    var ANAHTAR = 'mp-cerez';
    var SURUM = 1;
    var GECERLI_GUN = 365;
    var GTM_ID = 'GTM-P87GZJF';

    var pencere = document.getElementById('cerez-pencere');
    if (!pencere) return;
    var secimAlani = document.getElementById('cerez-secim');
    var kutuAnalitik = document.getElementById('cerez-analitik');
    var kutuHarici = document.getElementById('cerez-harici');
    var dugmeKaydet = pencere.querySelector('[data-cerez="kaydet"]');
    var dugmeTercih = pencere.querySelector('[data-cerez="tercih"]');

    function oku() {
        try {
            var v = JSON.parse(localStorage.getItem(ANAHTAR));
            if (v && v.v === SURUM && (Date.now() - v.t) < GECERLI_GUN * 864e5) return v;
        } catch (e) { }
        return null;
    }

    function yaz(analitik, harici) {
        var v = { v: SURUM, analitik: !!analitik, harici: !!harici, t: Date.now() };
        try { localStorage.setItem(ANAHTAR, JSON.stringify(v)); } catch (e) { }
        return v;
    }

    var gtmYuklendi = false;
    function gtmYukle() {
        if (gtmYuklendi) return;
        gtmYuklendi = true;
        window.dataLayer = window.dataLayer || [];
        window.dataLayer.push({ 'gtm.start': new Date().getTime(), event: 'gtm.js' });
        var s = document.createElement('script');
        s.async = true;
        s.src = 'https://www.googletagmanager.com/gtm.js?id=' + GTM_ID;
        document.head.appendChild(s);
    }

    function haritaYukle(kutu) {
        if (!kutu || !kutu.getAttribute('data-harita-src')) return;
        var f = document.createElement('iframe');
        f.className = 'mp-map';
        f.title = kutu.getAttribute('data-harita-baslik') || 'Harita';
        f.loading = 'lazy';
        f.referrerPolicy = 'no-referrer-when-downgrade';
        f.src = kutu.getAttribute('data-harita-src');
        kutu.removeAttribute('data-harita-src');
        kutu.innerHTML = '';
        kutu.appendChild(f);
    }

    function uygula(v) {
        if (v.analitik) gtmYukle();
        if (v.harici) {
            var kutular = document.querySelectorAll('[data-harita-src]');
            for (var i = 0; i < kutular.length; i++) haritaYukle(kutular[i]);
        }
    }

    // Analitik izni geri alınırsa Google Analytics çerezlerini sil
    function analitikCerezleriniSil() {
        var adlar = document.cookie.split(';').map(function (c) { return c.split('=')[0].trim(); })
            .filter(function (ad) { return ad === '_gid' || ad === '_gat' || ad.indexOf('_ga') === 0; });
        var parcalar = location.hostname.split('.');
        var alanlar = [''];
        for (var i = 0; i < parcalar.length - 1; i++) alanlar.push('; domain=.' + parcalar.slice(i).join('.'));
        adlar.forEach(function (ad) {
            alanlar.forEach(function (alan) {
                document.cookie = ad + '=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/' + alan;
            });
        });
    }

    function tercihleriAc(acik) {
        secimAlani.hidden = !acik;
        dugmeKaydet.hidden = !acik;
        dugmeTercih.hidden = acik;
    }

    function goster(tercihlerle) {
        var v = oku();
        kutuAnalitik.checked = !!(v && v.analitik);
        kutuHarici.checked = !!(v && v.harici);
        tercihleriAc(!!tercihlerle);
        pencere.hidden = false;
        var ilk = pencere.querySelector('[data-cerez="kabul"]');
        if (ilk) ilk.focus();
    }

    function sec(analitik, harici) {
        var onceki = oku();
        var v = yaz(analitik, harici);
        pencere.hidden = true;
        // Daha önce verilmiş bir izin geri alındıysa yüklenen betikleri kaldırmanın tek güvenli yolu sayfayı yenilemek
        if (onceki && ((onceki.analitik && !v.analitik) || (onceki.harici && !v.harici))) {
            if (onceki.analitik && !v.analitik) analitikCerezleriniSil();
            location.reload();
            return;
        }
        uygula(v);
    }

    pencere.addEventListener('click', function (e) {
        var d = e.target.closest('[data-cerez]');
        if (!d) return;
        var islem = d.getAttribute('data-cerez');
        if (islem === 'kabul') sec(true, true);
        else if (islem === 'red') sec(false, false);
        else if (islem === 'tercih') tercihleriAc(true);
        else if (islem === 'kaydet') sec(kutuAnalitik.checked, kutuHarici.checked);
    });

    document.addEventListener('click', function (e) {
        var ayar = e.target.closest('[data-cerez-ayar]');
        if (ayar) { e.preventDefault(); goster(true); return; }
        var harita = e.target.closest('[data-harita-goster]');
        if (harita) haritaYukle(harita.closest('[data-harita-src]'));
    });

    var kayitli = oku();
    if (kayitli) uygula(kayitli);
    else goster(false);
})();
