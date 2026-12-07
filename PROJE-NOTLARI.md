# Marvel Pilates Studio - Proje Notları

Bu dosya, yeni bir sohbet penceresinde kaldığımız yerden devam etmek için. Şifre veya sır içermez.

## Hedef
Pilates stüdyosu için tanıtım sitesi + müşteri girişi + ders rezervasyonu + paket/kalan ders takibi + bildirimler (push, e-posta, SMS) + yönetici paneli. Telefonda PWA olarak çalışacak (mağaza uygulaması yok). Başta ücretsiz/ucuz gidilecek, SMS kapalı başlar, ödeme ve video satışı sonraya.

## Teknoloji (karar verildi)
- .NET 8, ASP.NET Core MVC + Razor, 5 katman: Core, Entities, DataAccess, Business, WEB.UI
- MSSQL + EF Core, Identity (AppUser, AppRole, int)
- Arayüz Razor ile devam (7 Ara 2026 kararı: Angular'a geçilmeyecek; ileride müşteri paneli çok büyürse yalnız o kısım için yeniden düşünülür)
- Local veritabanı: `Server=localhost;Database=MarvelPilates;Trusted_Connection=True;TrustServerCertificate=True;` (appsettings.Development.json)
- Local adres: http://localhost:5165/
- Canlı: hosting SmarterASP.NET (ABD), domain GüzelHost (Türkiye). Canlı bağlantı bilgisi `appsettings.Production.json` ya da ortam değişkeninde olacak, repoya girmeyecek.

## Stüdyo bilgileri (2022 arşivinden, doğrulanacak)
- Stüdyo 2016'da kuruldu (kullanıcı, 7 Ara 2026). Eğitmen yazılarındaki 2017/2018 ifadeleri 2016 olarak düzeltildi; anasayfa başlığı "Altunizade'de 2016'dan beri pilates".
- Marvel Pilates Studio, Barbaros Mah., Tophanelioğlu Cad., Sırma Perde Sok., Özyurt Sitesi, A Blok, Daire 2, Altunizade, Üsküdar / İstanbul
- Tel: 0216 325 97 00, E-posta: info@marvelpilatesstudio.com
- Instagram: marvelpilatesstudio
- Dersler: aletli pilates, mat pilates, grup pilates, fonksiyonel egzersiz, kişisel antrenman
- Eski sayfalar: Anasayfa, Hizmetlerimiz, Biz Kimiz, Galeri, İletişim

## Renkler (onaylandı, 7 Ara 2026)
Kırmızı #C8102E, siyah #141414, beyaz #FFFFFF, krem #FAF6F4, gri #6B6460, açık pembe #F6E3E3. Kırmızı sadece düğme ve vurgu.

## Yapılanlar
- Canlı veritabanı bağlantısı koddan çıkarıldı, bağlantı ayardan okunuyor
- Repository sınıfı dependency injection kullanıyor (DbContext dışarıdan veriliyor)
- Program.cs middleware sırası düzeltildi
- .gitignore eklendi
- Local veritabanı kuruldu (Update-Database), proje localde çalışıyor
- Güvenlik (7 Ara 2026): `kayit-ol` kaldırıldı; Admin controller'lar `[Authorize(Roles = "Admin")]`; giriş sayfasında hata mesajları, "Beni hatırla", returnUrl, CSRF koruması; 5 hatalı denemede 15 dk kilit; çerez HttpOnly yapıldı (önceki `new CookieBuilder()` HttpOnly'yi kapatıyordu); ilk yönetici yalnızca Development'ta `Data/IdentitySeeder.cs` ile, bilgiler User Secrets'tan (`SeedAdmin:Email`, `SeedAdmin:Password`)

## Sıradaki adımlar (sırayla)
1. ~~Güvenlik~~ (tamamlandı, localde derlendi ve giriş denendi)
2. ~~Git~~ (tamamlandı: bin/obj/.vs takip edilmiyordu; değişiklikler f2c613e ile main'e commitlendi, push edilmedi)
3. ~~Best practice temizliği~~ (tamamlandı, 7 Ara 2026 tarayıcıda test edildi: /iletisim boş gönderim → 5 alanda Türkçe uyarı, yanlış toplama → uyarı ve bilgiler korunuyor, doğru gönderim → "Mesajınız alındı" (kayıt veritabanına yazıldıktan sonra gösteriliyor); /olmayan-sayfa → Türkçe 404, HTTP 404. Main'e commitlendi, push edilmedi)
4. ~~Tasarım~~ (tamamlandı, 7 Ara 2026, main'e commitlendi, push edilmedi): kırmızı/beyaz/siyah ön yüz Bootstrap 5.1 ile sıfırdan yapıldı. Tema: `wwwroot/css/marvel.css`, yazı tipi Jost; `_Layout` yeni (eski şablonun `assets/` CSS/JS dosyaları artık kullanılmıyor, silinmedi). Ekip kartları `Views/About/_Ekip.cshtml`, ders yan menüsü `Views/PartialView/Hizmetlerimiz.cshtml`. Masaüstü + mobil tarayıcıda denendi. Gece/gündüz modu var (sağ üstteki düğme; seçim tarayıcıda `mp-tema` olarak saklanır, seçim yoksa cihazın ayarı izlenir; gece logosu `img/logo-dark.png`). Beyza Nur Dalan ekipten çıkarıldı (sayfa, route ve kart silindi).
5. ~~PWA~~ (yapıldı 7 Ara 2026, commitlenmedi; Chrome'da service worker denemesi bekliyor): kısa ad "Marvel Pilates". Simgeler logodaki kırmızı "Marvel" yazısından beyaz kare zemine büyütülerek üretildi (`wwwroot/img/pwa/`: icon-192/512, maskable-192/512, apple-touch-icon, favicon-96); favicon.ico (16/32/48) yalnız "M" harfi (küçük boyda tüm yazı okunmuyordu; eskisi Visual Studio varsayılanıydı). `wwwroot/manifest.json`, `wwwroot/sw.js`, `wwwroot/offline.html`; `_Layout` başına manifest/simge etiketleri, sonuna SW kaydı. SW kuralı: sayfalar (HTML) hiç önbelleğe alınmaz (ileride müşteri paneli telefonda saklanmasın), internet yoksa offline.html; CSS/JS/resim/yazı tipi önbellekten verilip arka planda yenilenir; /Admin, giriş/çıkış ve POST'lara dokunulmaz. sw.js değişince içindeki SURUM artırılmalı. Claude uygulamasının gömülü tarayıcısı SW kaydetmiyor; deneme Chrome'da (F12 > Application). Kaynak logo 252x51 olduğundan simgeler büyütme; ileride yüksek çözünürlüklü/vektör logo bulunursa yeniden üretilmeli. Telefona yükleme canlıda HTTPS ister (adım 8).
5b. Ön yüz içerik eksikleri (7 Ara 2026, yerli/yabancı stüdyo siteleri incelendi; henüz yapılmadı):
   - Kolay/hemen: WhatsApp düğmesi (sabit, mobilde), SSS sayfası, "İlk dersiniz" rehberi (ne getirmeli, kaç dk önce gelmeli, hangi ders yeni başlayana uygun), ders kartlarına süre/seviye/kişi sayısı ("en fazla 3 kişilik gruplar" vurgusu)
   - Kullanıcı kararları (7 Ara 2026): fiyat sitede YOK ("bilgi alın"), deneme dersi gösterilmiyor, iptal kuralı yok (yönetici karar verir), grup en fazla 3 kişi, paketler ders sayılı
   - Kararı kullanıcıda: fiyat/paket sayfası (fiyatlar açık mı?), deneme/tanışma dersi teklifi, öğrenci yorumları (Google yorumları), MultiSport vb. kabul ediliyor mu, hediye kartı
   - 6. adımdan sonra (tablolardan beslenecek): haftalık ders programı (boş yer sayısıyla), "Ders ayırt" düğmesi, müşteri girişi menüde
   - İleride: blog/rehber yazıları (SEO), eğitmen sertifikaları detay, Google işletme kaydı yapısal veri (schema.org LocalBusiness)
5c. ~~KVKK / çerez~~ (yapıldı 7 Ara 2026, derleme + tarayıcı denemesi bekliyor, commitlenmedi):
   - Sayfalar: /kvkk-aydinlatma-metni, /cerez-politikasi, /acik-riza-metni (sağlık verisi; yazdırılabilir imza formu). Görünümler Views/Home/Aydinlatma|Cerez|AcikRiza.cshtml, route'lar HomeController'da; eski boş Privacy sayfası aydınlatmaya yönleniyor (Views/Home/Privacy.cshtml silinemedi, kullanılmıyor)
   - Çerez penceresi: _Layout sonunda + wwwroot/js/cerez.js + wwwroot/css/marvel-kvkk.css. Kabul / Reddet (eşit görünür) / Tercihler (Zorunlu, Analitik, Harici içerik). Seçim localStorage "mp-cerez", 1 yıl; metin değişirse cerez.js içindeki SURUM artırılmalı. GTM artık yalnız analitik onayıyla yükleniyor (head'deki GTM ve noscript kaldırıldı). Google Haritalar onaya kadar yüklenmiyor; "Haritayı göster" ile tek seferlik açılabiliyor. Altbilgide KVKK, Çerez Politikası, "Çerez tercihleri" bağlantıları
   - İletişim formu: "Aydınlatma Metni'ni okudum" zorunlu kutusu (ContactFormViewModel.AydinlatmaOkundu, sunucu tarafı doğrulama)
   - Müşteri tablosunda rıza alanları: KvkkInformedAt, HealthConsentGiven/At/Version/Method/RevokedAt. Boy/kilo/sağlık notu yalnız rıza varken kaydedilir, rıza geri alınınca silinir (CustomerManager)
   - YAPILACAK (hukuki, kullanıcı): resmi unvan ve vergi bilgisi panel > Ayarlar'dan girilecek (kullanıcı kendisi girecek); bir avukata/KVKK danışmanına okutulmalı; VERBİS kaydı gerekip gerekmediği kontrol (çalışan <50 ve ciro eşiği altı genelde muaf); hosting ABD'de → KVKK m.9 yurt dışı aktarım için standart sözleşme (imzadan sonra 5 iş günü içinde Kurul'a bildirim) ya da Türkiye'de hosting düşünülmeli; Google Fonts (Jost) yerel dosyaya alınırsa Google'a IP aktarımı kalkar (aydınlatma metnindeki cümle de çıkarılır)
6. ~~Pilates tabloları~~ (kod yazıldı 7 Ara 2026; derleme + migration bekliyor, commitlenmedi). Çalıştır: `tools\veritabani-guncelle.bat` (derler, PilatesTablolari migration'ını oluşturur, local DB'ye uygular; log tools\veritabani.log)
   - Tablolar (Entities/Concrete): Customer, Instructor, PackageDefinition, CustomerPackage, ClassSession, Reservation, StudioSetting; enum'lar Entities/Enums/PilatesEnums.cs (ClassType 1-5, ReservationStatus)
   - Kurallar (Business/Concrete): kalan ders = toplam - DeductsLesson=true rezervasyonlar; uygun paket otomatik seçilir (önce ders türüne özel, bitişi en yakın); kapasite dolunca kayıt yok; aynı derse tek kayıt; iptalde paketten düşüp düşmeyeceğine yönetici karar verir (Cancel(deductLesson), sonradan SetDeducts); stüdyo dersi iptal ederse kimseden düşmez; müşteri iptali ayarla kapalı (CustomerSelfCancel=false), müşteri kendi kaydı ayarla açık (CustomerSelfBooking=true); haftalık tekrar eden ders ekleme (AddWeekly)
   - Ayarlar (StudioSettings, seed): varsayılan kapasite 3, süre 50 dk (kullanıcı onayladı), açık rıza sürümü 1, veri sorumlusu bilgileri (id 6-10)
   - Saat: StudioClock.Now = UTC+3 (sunucu ABD'de, DateTime.Now kullanılmamalı)
   - Müşteri akışı (kullanıcıyla konuşuldu, 7 Ara 2026): yönetici müşteriyi panelden kaydeder (ad soyad, telefon, e-posta, adres, boy, kilo, sağlık notu); müşteri kendi hesabıyla girip kalan dersini, paket bitişini, geçmiş derslerini görür. Sağlık bilgisi yalnız açık rıza ile, sadece yönetici/eğitmen görür. Gerçek müşteri verisi girilmeden önce canlı veritabanı şifresi değiştirilmeli (eski şifre git geçmişinde).
6b. ~~Panel ekranları~~ (yazıldı 7 Ara 2026, derleme + deneme bekliyor). Önce `tools\veritabani-guncelle.bat` (artık genel: değişiklik varsa Guncelleme_yyyyMMddHHmm migration'ı oluşturup uygular)
   - Menü sadeleşti (AdminLTE demo menüsü kaldırıldı): Anasayfa (bugünün dersleri, yarın, aktif müşteri, 7 gün içinde biten / 1 dersi kalan paketler), Ders takvimi, Müşteriler, Paketler, Eğitmenler, İletişim formları, Ayarlar
   - Route'lar "panel/..." ile başlar: panel/ders-takvimi, panel/musteriler, panel/musteriler/{id}, panel/paketler, panel/egitmenler, panel/ayarlar
   - Ders takvimi: haftalık; ders ekle (kaç hafta tekrar), düzenle, iptal; derse müşteri kaydı (uygun paket otomatik; "paketsiz" = düşmeyen kayıt); yoklama Geldi/Gelmedi/Geri al; iptal "düşmesin"/"düşsün"; iptal edilmiş kayıtta sonradan "paketten düşür / geri ekle"
   - Müşteri sayfası: bilgiler, KVKK (aydınlatma, yurt dışı rızası, sağlık rızası ver/geri al + yazdırılabilir form), sağlık bilgileri (yalnız rıza varsa), paketler (kalan ders, uzat/değiştir, iptal), paket tanımla (fiyat/ödenen "2.500,00" ya da "2500" yazılabilir), ders geçmişi ve işlemleri
   - Ayarlar: varsayılan kişi/süre, müşteri kendi kaydı/iptali, veri sorumlusu unvanı, vergi bilgisi, adres, telefon, e-posta (KVKK sayfaları bunları ayarlardan okur)
   - Yurt dışı/ABD rızası tamamen kaldırıldı (kullanıcı kararı, 7 Ara 2026): ne panelde ne sitede ABD/yurt dışı aktarım kutusu veya metni var; aydınlatma metninde yalnız "barındırma firmasının sunucularında çalışır". Hosting yeri kararı sonra (yurt dışında kalırsa KVKK m.9 konusu yeniden ele alınmalı).
   - Panel tarayıcıda uçtan uca denendi (7 Ara 2026): ayarlar, paket ekle (2.500,50), eğitmen, müşteri (rıza + sağlık), paket tanımla, ders ekle (2 hafta), kayıt, çift kayıt reddi, Geldi/Geri al, iptal (düşmesin/düşsün), bitiş uzatma, rıza geri al/ver, düzenleme, ders düzenle/iptal; site: çerez penceresi Reddet → GTM yok, harita bekliyor, "Haritayı göster" çalışıyor, iletişim formu doğrulaması. Local veritabanında "Deneme Müşteri / Deneme Eğitmen / Deneme 8 Ders Aletli" deneme kayıtları var
   - Kilo veritabanında tek ondalık (70,25 → 70,3)
6c. ~~Üye girişi + Hesabım~~ (7 Ara 2026, migration uygulandı, tarayıcıda denendi: telefon "+90…" ile normalize kayıt, aynı telefon/e-posta (büyük harf dahil) reddi, boş e-posta ve işaretsiz aydınlatma sunucuda reddi, telefonla kod isteme, yanlış kod "4 deneme kaldı", doğru kodla giriş, Hesabım, Ayırt (kalan 8→7), müşteri panele giremiyor, çıkış, kayıtlı olmayan numara aynı ekranı görüyor ve kod gösterilmiyor). Yetkisi olmayan (örn. üye girişli müşteri) panel sayfasına girerse "yetkiniz yok" yerine doğrudan yönetici giriş sayfasına (/giris-yap?ReturnUrl=...) yönlenir (kullanıcı isteği)
   - Müşteri kaydı: ad soyad (en az 3), telefon, e-posta ve "aydınlatma bildirildi" zorunlu. Telefon tek biçimde saklanır (05551234567, Business/PhoneNumber.cs); aynı telefon ya da e-postayla ikinci müşteri kaydedilemez (iş kuralı + veritabanında benzersiz index). Kayıtta e-posta küçük harfe çevrilir
   - Üye girişi (şifresiz): sitede menüde "Üye girişi" (/uye-girisi) → telefon veya e-posta → e-postaya 6 haneli kod (10 dk geçerli, tek kullanım, 5 hatalı denemede geçersiz, 60 sn'de bir yeni kod, saatte en fazla 5 kod; IP başına 10 dk'da 10 istek) → /uye-girisi/kod → /hesabim. Kod veritabanında yalnız özet (hash) olarak tutulur (LoginCodes tablosu). Kayıtlı olmayan da aynı ekranı görür (kimin üye olduğu anlaşılmaz). Geliştirme ortamında SMTP ayarı yoksa kod ekranda gösterilir (canlıda asla)
   - İlk girişte müşteriye bir AppUser açılır (kullanıcı adı musteri{id}, iç e-posta musteri{id}@uye.marvelpilatesstudio.com, şifresiz) ve "Musteri" rolü verilir; yönetici hesabı üye girişiyle kullanılamaz. Oturum telefonda kalıcı (14 gün, kullandıkça uzar). Çıkış POST /uye-cikis
   - Hesabım (/hesabim): geçerli paketler (kalan ders, son gün), yaklaşan dersler (iptal yalnız ayar açıksa), 2 haftalık uygun boş derslere "Ayırt" (ayar açıksa, paketine uyanlar), geçmiş dersler
   - İleride: SMS paketi alınırsa kod SMS ile de gönderilebilir (LoginCodeMailSender yanına SmsSender)
   - Not: 7 Ara öncesi girilen "Deneme Müşteri" telefonu eski biçimde ("0555 000 00 00"); telefonla girişte bulunması için panelden bir kez kaydedilmeli
6d. ~~Sitede ders programı~~ (7 Ara 2026, tarayıcıda denendi: ziyaretçi "2 yer", üye "Kayıtlısınız", masaüstü 1366/1200 ve mobil). Menü artık 1200px altında hamburger (navbar-expand-xl), menü yazıları tek satır: /ders-programi (ProgramController, Views/Program). Menüde "Ders Programı", anasayfa ikinci düğmesi "Ders programı". Bu hafta + 3 hafta ileri; geçmiş saatler ve iptal dersler gösterilmez; her ders: saat, süre, tür, eğitmen, "X yer / Son 1 yer / Dolu". Üye girişliyse: kayıtlı olduğu derste "Kayıtlısınız", paketine uyan boş derste "Ayırt" (ayırtınca programa döner). Fiyat yok
6e. Sıradaki: içerik yönetimi (CMS): sitedeki belirli metin/bölümleri panelden düzenleme + blog (kullanıcı isteği, 7 Ara 2026)
7. Bildirimler (push + e-posta), sonra yönetici ayarları
8. Canlıya geçiş: SSL (Let's Encrypt), www kaydı, canlı veritabanı şifresini değiştir (eski şifre git geçmişinde); SSL sonrası çerez `SecurePolicy = Always` + `UseHttpsRedirection`/`UseHsts`; canlıda Admin rolü ve ilk yönetici nasıl oluşturulacak karar ver (seed şu an sadece Development); çıkış (`cikis-yap`) GET yerine POST yapılmalı

## Kullanıcı notları
- İletişim formu (7 Ara 2026): SMTP bilgileri appsettings.json "Smtp" bölümünde, şifre koddan çıkarıldı (local: User Secrets `Smtp:Password`, canlı: appsettings.Production.json). E-posta artık ziyaretçiye değil stüdyoya gidiyor (ziyaretçi Reply-To); ek alıcılar canlıda `Smtp:NotifyTo` listesine. Form için ContactFormViewModel + doğrulama, CSRF, IP başına 10 dk'da 5 gönderim sınırı, ziyaretçi IP'si doğru alınıyor (jsonip.com kaldırıldı), AntiXSS paketi kaldırıldı. Türkçe hata sayfası: /hata ve /hata/404 vb.
- ⚠️ Repo bir süre public kaldı: e-posta (iletisim@) ve canlı veritabanı şifreleri git geçmişinde açık. İkisi de değiştirilecek, repo tekrar private yapılacak.
- Local test girişleri: `tools\TEST-GIRISLERI.md` (sabit test yöneticisi + Deneme Müşteri; git dışı). Şifre `Mps2024.Project.WEB.UI\appsettings.Local.json` (git dışı, yalnız Development'ta okunur; IdentitySeeder.SeedDevelopmentTestAccountsAsync her açılışta hesabı oluşturur/şifreyi eşitler)
- Local çalıştırma: `tools\dev-kurulum.bat` (derler, siteyi açar; çıktılar tools\*.log)
- Bilgisayar yavaş (i3-4130, 8 GB RAM): Visual Studio ağır, gerekirse VS Code veya komut satırı derleme
- Kullanıcı C#, .NET Core, MSSQL, HTML/CSS biliyor; adım adım, sade anlatım istiyor
- Önemli kararlarda ve ücretli servislerde önce sorulacak
