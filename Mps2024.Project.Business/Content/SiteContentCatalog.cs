using System.Reflection;

namespace Mps2024.Project.Business.Content
{
    /// <summary>Panelde alanın nasıl düzenleneceği.</summary>
    public enum ContentKind
    {
        /// <summary>Tek satır yazı.</summary>
        Text,
        /// <summary>Birkaç satırlık düz yazı (biçimlendirme yok).</summary>
        TextArea,
        /// <summary>Zengin editörle yazı (kalın, başlık, liste, bağlantı, görsel). Kayıtta temizlenir.</summary>
        Html,
        /// <summary>Görsel adresi (yükleme ile doldurulur).</summary>
        Image,
        /// <summary>Bağlantı (https://...).</summary>
        Url
    }

    public record ContentField(string Key, string Label, ContentKind Kind, string Default, string? Hint = null, int MaxLength = 300);

    /// <summary>Panelde bir ekranda birlikte düzenlenen alanlar (genelde bir sayfa).</summary>
    public record ContentGroup(string Id, string Name, string? PageUrl, string? Description, IReadOnlyList<ContentField> Fields);

    /// <summary>
    /// Panelden düzenlenebilen tüm site metinleri ve varsayılanları.
    /// Panelde bir alan boş bırakılır ya da hiç girilmezse sitede buradaki varsayılan görünür (site hiç boş kalmaz).
    /// Yeni alan eklemek: buraya ekle, görünümde Icerik.Metin("anahtar") / Icerik.Html("anahtar") ile kullan. Migration gerekmez.
    /// Uzun varsayılan metinler Content/Varsayilan/*.html dosyalarında.
    /// </summary>
    public static class SiteContentCatalog
    {
        public const int SeoTitleMax = 70;
        public const int SeoDescriptionMax = 200;

        // --- Ortak yardımcılar ---
        private static ContentField SeoBaslik(string onek, string varsayilan) =>
            new($"{onek}.seo.baslik", "Arama motoru başlığı", ContentKind.Text, varsayilan,
                "Google'da ve tarayıcı sekmesinde görünür. Sonuna \"| Marvel Pilates Studio\" otomatik eklenir. En fazla 70 karakter.", SeoTitleMax);

        private static ContentField SeoAciklama(string onek, string varsayilan) =>
            new($"{onek}.seo.aciklama", "Arama motoru açıklaması", ContentKind.TextArea, varsayilan,
                "Google sonuçlarında başlığın altında görünen 1-2 cümle. En fazla 200 karakter.", SeoDescriptionMax);

        private static string Dosya(string ad)
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"varsayilan/{ad}.html")
                ?? throw new InvalidOperationException($"Varsayılan içerik bulunamadı: {ad}.html");
            using var r = new StreamReader(s);
            return r.ReadToEnd().Trim();
        }

        private static ContentGroup Ders(string id, string ad, string url, string ozet, string kartGorsel, string dosya, string seoAciklama,
            string sure, string seviye, string kisi) =>
            new($"ders-{id}", $"Ders: {ad}", url, "Ders kartı (anasayfa ve Hizmetlerimiz listesi) ve ders sayfası.", new[]
            {
                new ContentField($"ders.{id}.ad", "Ders adı", ContentKind.Text, ad, MaxLength: 60),
                new ContentField($"ders.{id}.ozet", "Kısa tanıtım (ders kartında)", ContentKind.TextArea, ozet, MaxLength: 200),
                new ContentField($"ders.{id}.sure", "Süre", ContentKind.Text, sure, "Ders kartında ve ders sayfasında kısa bilgi olarak görünür. Ör. \"50 dk\".", 30),
                new ContentField($"ders.{id}.seviye", "Seviye", ContentKind.Text, seviye, "Ör. \"Her seviye\", \"Yeni başlayana uygun\".", 40),
                new ContentField($"ders.{id}.kisi", "Kişi sayısı", ContentKind.Text, kisi, "Ör. \"En fazla 3 kişi\", \"Bire bir\".", 40),
                new ContentField($"ders.{id}.kartGorsel", "Kart görseli", ContentKind.Image, kartGorsel, "Listede küçük ve yatay görünür."),
                new ContentField($"ders.{id}.sayfaGorsel", "Sayfa görseli (isteğe bağlı)", ContentKind.Image, "", "Doluysa ders sayfasında yazının üstünde büyük gösterilir."),
                new ContentField($"ders.{id}.gorselAlt", "Görsel açıklaması", ContentKind.Text, ad, "Görme engelliler ve arama motorları için kısa açıklama.", 150),
                new ContentField($"ders.{id}.icerik", "Ders sayfası yazısı", ContentKind.Html, Dosya($"ders-{dosya}"), MaxLength: 20000),
                SeoBaslik($"ders.{id}", ad),
                SeoAciklama($"ders.{id}", seoAciklama)
            });

        private static ContentGroup Egitmen(string id, string ad, string unvan, string foto, string instagram, string url) =>
            new($"egitmen-{id}", $"Eğitmen: {ad}", url, "Eğitmen kartı (anasayfa ve Hakkımızda) ve eğitmen sayfası.", new[]
            {
                new ContentField($"egitmen.{id}.ad", "Ad soyad", ContentKind.Text, ad, MaxLength: 80),
                new ContentField($"egitmen.{id}.unvan", "Unvan", ContentKind.Text, unvan, MaxLength: 100),
                new ContentField($"egitmen.{id}.foto", "Fotoğraf", ContentKind.Image, foto, "Yatay fotoğraf uygun (yaklaşık 370x260 oranı)."),
                new ContentField($"egitmen.{id}.bio", "Özgeçmiş", ContentKind.Html, Dosya($"egitmen-{id}"), MaxLength: 20000),
                new ContentField($"egitmen.{id}.instagram", "Instagram adresi", ContentKind.Url, instagram, "https:// ile başlamalı."),
                SeoAciklama($"egitmen.{id}", $"{ad}: {unvan}, Marvel Pilates Studio, Altunizade.")
            });

        public static readonly IReadOnlyList<ContentGroup> Groups = new List<ContentGroup>
        {
            new("anasayfa", "Anasayfa", "/", "Anasayfadaki büyük giriş alanı ve bölüm başlıkları.", new[]
            {
                new ContentField("home.hero.baslik", "Büyük başlık", ContentKind.Text, "Altunizade'de 2016'dan beri pilates", MaxLength: 80),
                new ContentField("home.hero.yazi", "Başlık altı yazı", ContentKind.TextArea, "Aletli ve mat pilates, grup dersleri, fonksiyonel egzersiz ve kişisel antrenman.", MaxLength: 250),
                new ContentField("home.hero.dugme1", "1. düğme yazısı (İletişim'e gider)", ContentKind.Text, "Ders için bize yazın", MaxLength: 40),
                new ContentField("home.hero.dugme2", "2. düğme yazısı (Ders programı'na gider)", ContentKind.Text, "Ders programı", MaxLength: 40),
                new ContentField("home.hero.gorsel", "Büyük görsel", ContentKind.Image, "/assets/images/banner-1.jpg", "Geniş, yatay fotoğraf (en az 1600 px genişlik önerilir)."),
                new ContentField("home.hero.gorselAlt", "Büyük görsel açıklaması", ContentKind.Text, "Marvel Pilates Studio'da Cadillac pilates aleti", MaxLength: 150),
                new ContentField("home.dersler.baslik", "Dersler bölümü başlığı", ContentKind.Text, "Derslerimiz", MaxLength: 60),
                new ContentField("home.dersler.yazi", "Dersler bölümü yazısı", ContentKind.TextArea, "Hangi dersin size uygun olduğunu bize yazarak ya da arayarak sorabilirsiniz.", MaxLength: 250),
                new ContentField("home.ozel.baslik", "Tanıtım bölümü başlığı", ContentKind.Text, "Fonksiyonel egzersiz nedir?", MaxLength: 80),
                new ContentField("home.ozel.giris", "Tanıtım bölümü giriş cümlesi (büyük yazı)", ContentKind.TextArea, "Günlük hayatta yapılan hareketlerin egzersize uyarlanmış hali olarak düşünülebilir. Aynı anda iki ya da daha fazla eklemli hareketlerdir.", MaxLength: 400),
                new ContentField("home.ozel.icerik", "Tanıtım bölümü yazısı", ContentKind.Html, Dosya("anasayfa-ozel"), MaxLength: 5000),
                new ContentField("home.ozel.dugme", "Tanıtım bölümü düğmesi (Fonksiyonel Egzersiz sayfasına gider)", ContentKind.Text, "Devamını oku", MaxLength: 40),
                new ContentField("home.ozel.gorsel", "Tanıtım bölümü görseli", ContentKind.Image, "/assets/images/feature-image.jpg"),
                new ContentField("home.ozel.gorselAlt", "Tanıtım bölümü görsel açıklaması", ContentKind.Text, "Fonksiyonel egzersiz", MaxLength: 150),
                new ContentField("home.ekip.baslik", "Eğitmenler bölümü başlığı", ContentKind.Text, "Eğitmenlerimiz", MaxLength: 60),
                SeoBaslik("home", "Marvel Pilates Studio | Altunizade, Üsküdar"),
                SeoAciklama("home", "Altunizade, Üsküdar'da aletli pilates, mat pilates, grup pilates, fonksiyonel egzersiz ve kişisel antrenman.")
            }),
            new("hizmetler", "Hizmetlerimiz sayfası", "/hizmetlerimiz", "Tüm derslerin listelendiği sayfanın başlığı. Derslerin kendisi aşağıdaki \"Ders\" bölümlerinde.", new[]
            {
                new ContentField("hizmetler.baslik", "Sayfa başlığı", ContentKind.Text, "Hizmetlerimiz", MaxLength: 60),
                new ContentField("hizmetler.yazi", "Başlık altı yazı", ContentKind.TextArea, "Beş farklı ders veriyoruz. Hangisinin size uygun olduğunu bilmiyorsanız bize yazın ya da arayın.", MaxLength: 300),
                SeoBaslik("hizmetler", "Hizmetlerimiz"),
                SeoAciklama("hizmetler", "Marvel Pilates Studio dersleri: aletli pilates, mat pilates, grup pilates, fonksiyonel egzersiz ve kişisel antrenman.")
            }),
            Ders("aletli", "Aletli Pilates", "/aletli-pilates", "Reformer, Cadillac, Chair ve Barrel gibi yaylı aletlerle yapılan egzersiz sistemi.", "/assets/images/product_01.jpg", "aletli",
                "Altunizade'de aletli pilates: Reformer, Cadillac, Chair ve Barrel ile en fazla 3 kişilik gruplarda eğitmen eşliğinde ders.",
                "50 dk", "Her seviye", "En fazla 3 kişi"),
            Ders("mat", "Mat Pilates", "/mat-pilates", "Minder üzerinde, genellikle grup halinde yapılan egzersiz bütünü.", "/assets/images/product_02.jpg", "mat",
                "Altunizade'de mat pilates: merkez (core) güçlendirme, esneklik ve duruş için eğitmen eşliğinde ders.",
                "50 dk", "Her seviye", "En fazla 3 kişi"),
            Ders("grup", "Grup Pilates", "/grup-pilates", "Eğitmen eşliğinde, birkaç kişilik gruplarla yapılan pilates dersleri.", "/assets/images/product_04.jpg", "grup",
                "Altunizade'de grup pilates: eğitmen eşliğinde, küçük gruplarla pilates dersleri.",
                "50 dk", "Her seviye", "En fazla 3 kişi"),
            Ders("fonksiyonel", "Fonksiyonel Egzersiz", "/fonksiyonel-egzersiz", "Günlük hayattaki hareketlerin egzersize uyarlanmış hali.", "/assets/images/product_03.jpg", "fonksiyonel",
                "Fonksiyonel egzersiz: günlük hayattaki hareketlerin egzersize uyarlanmış hali. Kuvvet, denge ve koordinasyon için.",
                "50 dk", "Her seviye", "En fazla 3 kişi"),
            Ders("kisisel", "Kişisel Antrenman", "/kisisel-antrenman", "Hedefinize, sağlık durumunuza ve seviyenize göre hazırlanan bire bir program.", "/assets/images/product_05.jpg", "kisisel",
                "Kişisel antrenman: hedefinize, sağlık durumunuza ve seviyenize göre hazırlanan bire bir program.",
                "50 dk", "Her seviye", "Bire bir"),
            new("hakkimizda", "Hakkımızda sayfası", "/hakkimizda", null, new[]
            {
                new ContentField("hakkimizda.baslik", "Sayfa başlığı", ContentKind.Text, "Hakkımızda", MaxLength: 60),
                new ContentField("hakkimizda.yazi", "Tanıtım yazısı", ContentKind.TextArea, "Marvel Pilates Studio, Serkan Salihoğlu'nun 2016'da Altunizade'de kurduğu bir pilates stüdyosu. Derslerimizi Türkiye Cimnastik Federasyonu ve uluslararası pilates okullarından belgeli eğitmenlerimiz veriyor.", MaxLength: 1000),
                new ContentField("hakkimizda.ekipBaslik", "Ekip bölümü başlığı", ContentKind.Text, "Ekibimiz", MaxLength: 60),
                SeoBaslik("hakkimizda", "Hakkımızda"),
                SeoAciklama("hakkimizda", "Marvel Pilates Studio 2016'dan beri Altunizade'de. Belgeli eğitmenlerimiz Serkan ve Elif Salihoğlu ile tanışın.")
            }),
            Egitmen("serkan", "Serkan Salihoğlu", "Kurucu, pilates eğitmeni", "/assets/images/team_01.jpg", "https://www.instagram.com/salihogluserkan/", "/serkan-salihoglu"),
            Egitmen("elif", "Elif Salihoğlu", "Pilates ve fitness eğitmeni", "/assets/images/team_02.jpg", "https://www.instagram.com/pilateselifsalihoglu/", "/elif-salihoglu"),
            new("galeri", "Galeri sayfası", "/galeri", "Fotoğrafların kendisi panelde \"Galeri\" menüsünden yönetilir.", new[]
            {
                new ContentField("galeri.baslik", "Sayfa başlığı", ContentKind.Text, "Galeri", MaxLength: 60),
                new ContentField("galeri.yazi", "Başlık altı yazı", ContentKind.TextArea, "Stüdyomuzdan ve derslerimizden kareler.", MaxLength: 300),
                SeoBaslik("galeri", "Galeri"),
                SeoAciklama("galeri", "Marvel Pilates Studio'dan fotoğraflar: stüdyomuz, aletlerimiz ve derslerimiz.")
            }),
            new("iletisim", "İletişim bilgileri", "/iletisim", "Telefon, e-posta ve adres sitedeki her yerde (menü, anasayfa, sayfa altı, İletişim) buradan gösterilir. KVKK metinlerindeki resmi bilgiler ise Ayarlar'da.", new[]
            {
                new ContentField("iletisim.telefon", "Telefon", ContentKind.Text, "0216 325 97 00", "Yazdığınız gibi gösterilir; arama bağlantısı rakamlardan otomatik oluşur.", 30),
                new ContentField("iletisim.eposta", "E-posta", ContentKind.Text, "info@marvelpilatesstudio.com", MaxLength: 150),
                new ContentField("iletisim.adres", "Adres", ContentKind.TextArea, "Barbaros Mah., Tophanelioğlu Cad., Sırma Perde Sok., Özyurt Sitesi, A Blok, Daire 2, Altunizade, Üsküdar / İstanbul", MaxLength: 400),
                new ContentField("iletisim.instagram", "Instagram adresi", ContentKind.Url, "https://www.instagram.com/marvelpilatesstudio/"),
                new ContentField("iletisim.whatsapp", "WhatsApp numarası", ContentKind.Text, "",
                    "Cep numarası, ör. 0532 123 45 67. Doluysa sitenin sağ altında sabit WhatsApp düğmesi görünür; boşsa düğme yok.", 30),
                new ContentField("iletisim.whatsappMesaj", "WhatsApp hazır mesajı", ContentKind.Text, "Merhaba, dersleriniz hakkında bilgi almak istiyorum.",
                    "Ziyaretçi düğmeye basınca mesaj kutusuna yazılı gelir; göndermeden değiştirebilir.", 200),
                new ContentField("iletisim.baslik", "İletişim sayfası başlığı", ContentKind.Text, "İletişim", MaxLength: 60),
                new ContentField("iletisim.yazi", "İletişim sayfası yazısı", ContentKind.TextArea, "Ders bilgisi ve randevu için formu doldurun ya da bizi arayın. Mesajınıza en kısa sürede dönüş yaparız.", MaxLength: 400),
                new ContentField("iletisim.ziyaretBaslik", "Sayfa altı adres bölümü başlığı", ContentKind.Text, "Stüdyomuz Altunizade'de", MaxLength: 80),
                SeoBaslik("iletisim", "İletişim"),
                SeoAciklama("iletisim", "Marvel Pilates Studio iletişim: 0216 325 97 00, Altunizade, Üsküdar / İstanbul. Ders bilgisi için bize yazın.")
            }),
            new("program", "Ders programı sayfası", "/ders-programi", "Derslerin kendisi panelde \"Ders takvimi\"nden girilir. Programın sitede görünmesi: Ayarlar > \"Sitede ders programı gösterilsin\" (varsayılan Hayır). Program kapalıyken aşağıdaki \"Program kapalıyken yazı\" görünür; o da boşsa sayfa ve menüdeki bağlantı gizlenir.", new[]
            {
                new ContentField("program.kapaliYazi", "Program kapalıyken yazı (isteğe bağlı)", ContentKind.Html, "",
                    "Ders programı sitede gösterilmezken sayfada bu yazı görünür (örn. ders saatlerimiz, nasıl kayıt olunur). Program açıkken programın üstünde görünür. Boşsa görünmez.", 4000),
                new ContentField("program.baslik", "Sayfa başlığı", ContentKind.Text, "Ders programı", MaxLength: 60),
                new ContentField("program.yazi", "Başlık altı yazı", ContentKind.TextArea, "Gruplarımız en fazla 3 kişilik. Derse katılmak için üye girişi yapıp yerinizi ayırtabilir ya da bizi arayabilirsiniz.", MaxLength: 400),
                SeoBaslik("program", "Ders programı"),
                SeoAciklama("program", "Marvel Pilates Studio haftalık ders programı: aletli pilates, mat pilates, grup pilates, fonksiyonel egzersiz ve kişisel antrenman saatleri.")
            }),
            new("sss", "Sıkça sorulan sorular", "/sss", "Her soruyu \"Başlık 3\" yapıp cevabını altına normal paragraf olarak yazın.", new[]
            {
                new ContentField("sss.baslik", "Sayfa başlığı", ContentKind.Text, "Sıkça sorulan sorular", MaxLength: 60),
                new ContentField("sss.yazi", "Başlık altı yazı", ContentKind.TextArea, "Aklınıza takılan başka bir şey olursa bize yazın ya da arayın.", MaxLength: 300),
                new ContentField("sss.icerik", "Sorular ve cevaplar", ContentKind.Html, Dosya("sss"), MaxLength: 20000),
                SeoBaslik("sss", "Sıkça sorulan sorular"),
                SeoAciklama("sss", "Marvel Pilates Studio hakkında sık sorulanlar: dersler, gruplar, paketler, ders ayırtma ve iptal.")
            }),
            new("ilkders", "İlk dersiniz", "/ilk-dersiniz", "Stüdyoya ilk kez gelecekler için rehber.", new[]
            {
                new ContentField("ilkders.baslik", "Sayfa başlığı", ContentKind.Text, "İlk dersiniz", MaxLength: 60),
                new ContentField("ilkders.yazi", "Başlık altı yazı", ContentKind.TextArea, "Stüdyomuza ilk kez geleceksiniz? Ne getirmeniz, ne zaman gelmeniz ve hangi dersle başlamanız gerektiğini burada bulabilirsiniz.", MaxLength: 300),
                new ContentField("ilkders.icerik", "Rehber yazısı", ContentKind.Html, Dosya("ilk-ders"), MaxLength: 20000),
                SeoBaslik("ilkders", "İlk dersiniz"),
                SeoAciklama("ilkders", "Marvel Pilates Studio'da ilk dersinize gelmeden önce: ne giymeli, ne getirmeli, ne zaman gelmeli, hangi dersle başlamalı.")
            }),
            new("blog", "Blog sayfası", "/blog", "Yazıların kendisi panelde \"Blog\" menüsünden yönetilir.", new[]
            {
                new ContentField("blog.baslik", "Sayfa başlığı", ContentKind.Text, "Blog", MaxLength: 60),
                new ContentField("blog.yazi", "Başlık altı yazı", ContentKind.TextArea, "Pilates, egzersiz ve sağlıklı yaşam üzerine yazılarımız.", MaxLength: 300),
                SeoBaslik("blog", "Blog"),
                SeoAciklama("blog", "Marvel Pilates Studio blogu: pilates, egzersiz ve sağlıklı yaşam üzerine yazılar.")
            })
        };

        private static readonly Dictionary<string, ContentField> _byKey =
            Groups.SelectMany(g => g.Fields).ToDictionary(f => f.Key, StringComparer.Ordinal);

        public static ContentField? Find(string key) => _byKey.TryGetValue(key, out var f) ? f : null;

        public static ContentGroup? FindGroup(string id) => Groups.FirstOrDefault(g => g.Id == id);

        /// <summary>
        /// "0532 123 45 67" / "+90 532 ..." / "532..." → "https://wa.me/905321234567?text=...".
        /// Numara boşsa ya da Türkiye cep numarası biçimine uymuyorsa null (düğme gösterilmez).
        /// </summary>
        public static string? WhatsAppHref(string numara, string mesaj)
        {
            var r = new string((numara ?? "").Where(char.IsDigit).ToArray());
            if (r.StartsWith("90")) r = r[2..];
            if (r.StartsWith("0")) r = r[1..];
            if (r.Length != 10 || r[0] != '5') return null;
            var url = "https://wa.me/90" + r;
            return string.IsNullOrWhiteSpace(mesaj) ? url : url + "?text=" + Uri.EscapeDataString(mesaj.Trim());
        }

        /// <summary>"0216 325 97 00" → "tel:02163259700"</summary>
        public static string TelHref(string telefon) => "tel:" + new string(telefon.Where(c => char.IsDigit(c) || c == '+').ToArray());
    }
}
