/* Panel: içerik, galeri ve blog ekranları.
   - Zengin editör (Summernote, Türkçe); editöre eklenen görseller base64 yerine /uploads klasörüne yüklenir
   - Görsel alanları (_GorselAlani): dosya seç → küçült → yükle → adres kutusuna yaz
   - Büyük fotoğraflar yüklenmeden önce tarayıcıda en fazla 2000 px'e küçültülür (JPEG %85)
   - data-sayac olan kutularda karakter sayacı */
var PanelIcerik = (function () {
    var MAX_KENAR = 2000, MAX_BOYUT = 5 * 1024 * 1024, KUCULT_ESIK = 1.5 * 1024 * 1024;
    var TURLER = ['image/jpeg', 'image/png', 'image/webp'];

    function token() {
        var t = document.querySelector('input[name="__RequestVerificationToken"]');
        return t ? t.value : '';
    }

    function resimYukle(dosya) {
        return new Promise(function (ok, hata) {
            var url = URL.createObjectURL(dosya), img = new Image();
            img.onload = function () { URL.revokeObjectURL(url); ok(img); };
            img.onerror = function () { URL.revokeObjectURL(url); hata(new Error('Görsel okunamadı.')); };
            img.src = url;
        });
    }

    // Büyük fotoğrafı küçültür; küçükse olduğu gibi döner
    async function kucult(dosya) {
        if (TURLER.indexOf(dosya.type) < 0) throw new Error('Yalnız JPG, PNG ve WEBP görseller yüklenebilir.');
        var img = await resimYukle(dosya);
        var w = img.naturalWidth, h = img.naturalHeight, buyuk = Math.max(w, h);
        if (buyuk <= MAX_KENAR && dosya.size <= KUCULT_ESIK) return dosya;
        var oran = Math.min(1, MAX_KENAR / buyuk);
        var c = document.createElement('canvas');
        c.width = Math.round(w * oran); c.height = Math.round(h * oran);
        var ctx = c.getContext('2d');
        ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, c.width, c.height); // PNG saydamlığı beyaz olur
        ctx.drawImage(img, 0, 0, c.width, c.height);
        var blob = await new Promise(function (ok) { c.toBlob(ok, 'image/jpeg', 0.85); });
        if (!blob) return dosya;
        var ad = (dosya.name || 'gorsel').replace(/\.[^.]+$/, '') + '.jpg';
        return new File([blob], ad, { type: 'image/jpeg' });
    }

    async function yukle(dosya, adres) {
        var hazir = await kucult(dosya);
        if (hazir.size > MAX_BOYUT) throw new Error('Görsel en fazla 5 MB olabilir.');
        var fd = new FormData();
        fd.append('dosya', hazir, hazir.name);
        var yanit = await fetch(adres || '/panel/gorsel-yukle', {
            method: 'POST', body: fd, credentials: 'same-origin',
            headers: { 'RequestVerificationToken': token() }
        });
        var veri = null;
        try { veri = await yanit.json(); } catch (e) { }
        if (!yanit.ok || !veri || !veri.url) {
            throw new Error((veri && veri.hata) || (yanit.status === 413 ? 'Dosya çok büyük.' : 'Yükleme başarısız (' + yanit.status + ').'));
        }
        return veri.url;
    }

    function gorselAlanlari() {
        document.querySelectorAll('.js-gorsel').forEach(function (kutu) {
            var url = kutu.querySelector('.js-gorsel-url'), dosya = kutu.querySelector('.js-gorsel-dosya'),
                onizleme = kutu.querySelector('.js-gorsel-onizleme'), durum = kutu.querySelector('.js-gorsel-durum'),
                temizle = kutu.querySelector('.js-gorsel-temizle');
            function goster() {
                var v = url.value.trim();
                onizleme.hidden = !v;
                if (v) onizleme.src = v;
            }
            url.addEventListener('input', goster);
            temizle.addEventListener('click', function () { url.value = ''; goster(); durum.className = 'small ml-1 js-gorsel-durum text-muted'; durum.textContent = 'Kaldırıldı; kaydedince geçerli olur.'; });
            dosya.addEventListener('change', async function () {
                var f = dosya.files && dosya.files[0];
                if (!f) return;
                durum.className = 'small ml-1 js-gorsel-durum text-muted';
                durum.textContent = 'Yükleniyor...';
                try {
                    url.value = await yukle(f);
                    goster();
                    durum.className = 'small ml-1 js-gorsel-durum text-success';
                    durum.textContent = 'Yüklendi. Kaydetmeyi unutmayın.';
                } catch (e) {
                    durum.className = 'small ml-1 js-gorsel-durum text-danger';
                    durum.textContent = e.message;
                }
                dosya.value = '';
            });
        });
    }

    function editorler() {
        if (!window.jQuery || !jQuery.fn.summernote) return;
        jQuery('.js-editor').each(function () {
            var $e = jQuery(this);
            $e.summernote({
                lang: 'tr-TR',
                height: 360,
                styleTags: ['p', 'h2', 'h3', 'h4', 'blockquote'],
                toolbar: [
                    ['style', ['style']],
                    ['font', ['bold', 'italic', 'underline', 'clear']],
                    ['para', ['ul', 'ol']],
                    ['insert', ['link', 'picture', 'hr']],
                    ['view', ['undo', 'redo', 'codeview', 'fullscreen']]
                ],
                callbacks: {
                    onImageUpload: async function (dosyalar) {
                        for (var i = 0; i < dosyalar.length; i++) {
                            try { $e.summernote('insertImage', await yukle(dosyalar[i]), function ($img) { $img.attr('alt', ''); $img.css('width', ''); }); }
                            catch (err) { alert(err.message); }
                        }
                    }
                }
            });
        });
        // Kaydederken editör içeriği kutuya yazılır
        document.querySelectorAll('.js-icerik-form').forEach(function (form) {
            form.addEventListener('submit', function () {
                jQuery(form).find('.js-editor').each(function () {
                    var $e = jQuery(this);
                    if ($e.summernote('codeview.isActivated')) $e.summernote('codeview.deactivate');
                    $e.val($e.summernote('code'));
                });
            });
        });
    }

    function sayaclar() {
        document.querySelectorAll('[data-sayac][maxlength]').forEach(function (k) {
            var s = document.createElement('small');
            s.className = 'form-text text-muted text-right';
            k.insertAdjacentElement('afterend', s);
            function yaz() { s.textContent = k.value.length + ' / ' + k.getAttribute('maxlength'); }
            k.addEventListener('input', yaz);
            yaz();
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        gorselAlanlari();
        editorler();
        sayaclar();
    });

    return { yukle: yukle, kucult: kucult };
})();
