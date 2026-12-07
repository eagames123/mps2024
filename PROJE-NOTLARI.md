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
5. PWA: manifest, service worker, ikonlar
6. Pilates tabloları: müşteri, paket, ders, rezervasyon, ayarlar
7. Bildirimler (push + e-posta), sonra yönetici ayarları
8. Canlıya geçiş: SSL (Let's Encrypt), www kaydı, canlı veritabanı şifresini değiştir (eski şifre git geçmişinde); SSL sonrası çerez `SecurePolicy = Always` + `UseHttpsRedirection`/`UseHsts`; canlıda Admin rolü ve ilk yönetici nasıl oluşturulacak karar ver (seed şu an sadece Development); çıkış (`cikis-yap`) GET yerine POST yapılmalı

## Kullanıcı notları
- İletişim formu (7 Ara 2026): SMTP bilgileri appsettings.json "Smtp" bölümünde, şifre koddan çıkarıldı (local: User Secrets `Smtp:Password`, canlı: appsettings.Production.json). E-posta artık ziyaretçiye değil stüdyoya gidiyor (ziyaretçi Reply-To); ek alıcılar canlıda `Smtp:NotifyTo` listesine. Form için ContactFormViewModel + doğrulama, CSRF, IP başına 10 dk'da 5 gönderim sınırı, ziyaretçi IP'si doğru alınıyor (jsonip.com kaldırıldı), AntiXSS paketi kaldırıldı. Türkçe hata sayfası: /hata ve /hata/404 vb.
- ⚠️ Repo bir süre public kaldı: e-posta (iletisim@) ve canlı veritabanı şifreleri git geçmişinde açık. İkisi de değiştirilecek, repo tekrar private yapılacak.
- Local çalıştırma: `tools\dev-kurulum.bat` (derler, siteyi açar; çıktılar tools\*.log)
- Bilgisayar yavaş (i3-4130, 8 GB RAM): Visual Studio ağır, gerekirse VS Code veya komut satırı derleme
- Kullanıcı C#, .NET Core, MSSQL, HTML/CSS biliyor; adım adım, sade anlatım istiyor
- Önemli kararlarda ve ücretli servislerde önce sorulacak
