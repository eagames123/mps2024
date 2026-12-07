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
   - YAPILACAK (hukuki, kullanıcı): metinlerde veri sorumlusunun resmi unvanı (şahıs/şirket adı, vergi no) eklenmeli; bir avukata/KVKK danışmanına okutulmalı; VERBİS kaydı gerekip gerekmediği kontrol (çalışan <50 ve ciro eşiği altı genelde muaf); hosting ABD'de → KVKK m.9 yurt dışı aktarım için standart sözleşme (imzadan sonra 5 iş günü içinde Kurul'a bildirim) ya da Türkiye'de hosting düşünülmeli; Google Fonts (Jost) yerel dosyaya alınırsa Google'a IP aktarımı kalkar (aydınlatma metnindeki cümle de çıkarılır)
6. ~~Pilates tabloları~~ (kod yazıldı 7 Ara 2026; derleme + migration bekliyor, commitlenmedi). Çalıştır: `tools\veritabani-guncelle.bat` (derler, PilatesTablolari migration'ını oluşturur, local DB'ye uygular; log tools\veritabani.log)
   - Tablolar (Entities/Concrete): Customer, Instructor, PackageDefinition, CustomerPackage, ClassSession, Reservation, StudioSetting; enum'lar Entities/Enums/PilatesEnums.cs (ClassType 1-5, ReservationStatus)
   - Kurallar (Business/Concrete): kalan ders = toplam - DeductsLesson=true rezervasyonlar; uygun paket otomatik seçilir (önce ders türüne özel, bitişi en yakın); kapasite dolunca kayıt yok; aynı derse tek kayıt; iptalde paketten düşüp düşmeyeceğine yönetici karar verir (Cancel(deductLesson), sonradan SetDeducts); stüdyo dersi iptal ederse kimseden düşmez; müşteri iptali ayarla kapalı (CustomerSelfCancel=false), müşteri kendi kaydı ayarla açık (CustomerSelfBooking=true); haftalık tekrar eden ders ekleme (AddWeekly)
   - Ayarlar (StudioSettings, seed): varsayılan kapasite 3, süre 50 dk (doğrulanmalı), açık rıza sürümü 1
   - Saat: StudioClock.Now = UTC+3 (sunucu ABD'de, DateTime.Now kullanılmamalı)
   - Müşteri akışı (kullanıcıyla konuşuldu, 7 Ara 2026): yönetici müşteriyi panelden kaydeder (ad soyad, telefon, e-posta, adres, boy, kilo, sağlık notu); müşteri kendi hesabıyla girip kalan dersini, paket bitişini, geçmiş derslerini görür. Sağlık bilgisi yalnız açık rıza ile, sadece yönetici/eğitmen görür. Gerçek müşteri verisi girilmeden önce canlı veritabanı şifresi değiştirilmeli (eski şifre git geçmişinde).
6b. Panel ekranları (sıradaki): yönetici paneline Müşteriler (liste/ekle/düzenle, rıza işaretleme + yazdırılabilir rıza formu), Paket tanımları, Müşteriye paket sat, Ders takvimi (haftalık, ekle/tekrarla/iptal), Derse kayıt + yoklama (Geldi/Gelmedi) + iptalde "paketten düşsün mü?" sorusu, Ayarlar. Sonra müşteri paneli (kalan ders, paket bitişi, geçmiş, ders ayırt) ve sitede ders programı
7. Bildirimler (push + e-posta), sonra yönetici ayarları
8. Canlıya geçiş: SSL (Let's Encrypt), www kaydı, canlı veritabanı şifresini değiştir (eski şifre git geçmişinde); SSL sonrası çerez `SecurePolicy = Always` + `UseHttpsRedirection`/`UseHsts`; canlıda Admin rolü ve ilk yönetici nasıl oluşturulacak karar ver (seed şu an sadece Development); çıkış (`cikis-yap`) GET yerine POST yapılmalı

## Kullanıcı notları
- İletişim formu (7 Ara 2026): SMTP bilgileri appsettings.json "Smtp" bölümünde, şifre koddan çıkarıldı (local: User Secrets `Smtp:Password`, canlı: appsettings.Production.json). E-posta artık ziyaretçiye değil stüdyoya gidiyor (ziyaretçi Reply-To); ek alıcılar canlıda `Smtp:NotifyTo` listesine. Form için ContactFormViewModel + doğrulama, CSRF, IP başına 10 dk'da 5 gönderim sınırı, ziyaretçi IP'si doğru alınıyor (jsonip.com kaldırıldı), AntiXSS paketi kaldırıldı. Türkçe hata sayfası: /hata ve /hata/404 vb.
- ⚠️ Repo bir süre public kaldı: e-posta (iletisim@) ve canlı veritabanı şifreleri git geçmişinde açık. İkisi de değiştirilecek, repo tekrar private yapılacak.
- Local çalıştırma: `tools\dev-kurulum.bat` (derler, siteyi açar; çıktılar tools\*.log)
- Bilgisayar yavaş (i3-4130, 8 GB RAM): Visual Studio ağır, gerekirse VS Code veya komut satırı derleme
- Kullanıcı C#, .NET Core, MSSQL, HTML/CSS biliyor; adım adım, sade anlatım istiyor
- Önemli kararlarda ve ücretli servislerde önce sorulacak
