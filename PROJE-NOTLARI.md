# Marvel Pilates Studio - Proje Notları

Bu dosya, yeni bir sohbet penceresinde kaldığımız yerden devam etmek için. Şifre veya sır içermez.

## Hedef
Pilates stüdyosu için tanıtım sitesi + müşteri girişi + ders rezervasyonu + paket/kalan ders takibi + bildirimler (push, e-posta, SMS) + yönetici paneli. Telefonda PWA olarak çalışacak (mağaza uygulaması yok). Başta ücretsiz/ucuz gidilecek, SMS kapalı başlar, ödeme ve video satışı sonraya.

## Teknoloji (karar verildi)
- .NET 8, ASP.NET Core MVC + Razor, 5 katman: Core, Entities, DataAccess, Business, WEB.UI
- MSSQL + EF Core, Identity (AppUser, AppRole, int)
- Arayüz Razor ile devam; Angular ileride istenirse eklenir
- Local veritabanı: `Server=localhost;Database=MarvelPilates;Trusted_Connection=True;TrustServerCertificate=True;` (appsettings.Development.json)
- Local adres: http://localhost:5165/
- Canlı: hosting SmarterASP.NET (ABD), domain GüzelHost (Türkiye). Canlı bağlantı bilgisi `appsettings.Production.json` ya da ortam değişkeninde olacak, repoya girmeyecek.

## Stüdyo bilgileri (2022 arşivinden, doğrulanacak)
- Marvel Pilates Studio, Barbaros Mah., Tophanelioğlu Cad., Sırma Perde Sok., Özyurt Sitesi, A Blok, Daire 2, Altunizade, Üsküdar / İstanbul
- Tel: 0216 325 97 00, E-posta: info@marvelpilatesstudio.com
- Instagram: marvelpilatesstudio
- Dersler: aletli pilates, mat pilates, grup pilates, fonksiyonel egzersiz, kişisel antrenman
- Eski sayfalar: Anasayfa, Hizmetlerimiz, Biz Kimiz, Galeri, İletişim

## Renk önerisi (onay bekliyor)
Kırmızı #C8102E, siyah #141414, beyaz #FFFFFF, krem #FAF6F4, gri #6B6460, açık pembe #F6E3E3. Kırmızı sadece düğme ve vurgu.

## Yapılanlar
- Canlı veritabanı bağlantısı koddan çıkarıldı, bağlantı ayardan okunuyor
- Repository sınıfı dependency injection kullanıyor (DbContext dışarıdan veriliyor)
- Program.cs middleware sırası düzeltildi
- .gitignore eklendi
- Local veritabanı kuruldu (Update-Database), proje localde çalışıyor
- Güvenlik (7 Ara 2026): `kayit-ol` kaldırıldı; Admin controller'lar `[Authorize(Roles = "Admin")]`; giriş sayfasında hata mesajları, "Beni hatırla", returnUrl, CSRF koruması; 5 hatalı denemede 15 dk kilit; çerez HttpOnly yapıldı (önceki `new CookieBuilder()` HttpOnly'yi kapatıyordu); ilk yönetici yalnızca Development'ta `Data/IdentitySeeder.cs` ile, bilgiler User Secrets'tan (`SeedAdmin:Email`, `SeedAdmin:Password`)

## Sıradaki adımlar (sırayla)
1. ~~Güvenlik~~ (tamamlandı; derleme ve giriş localde denenecek)
2. Git: bin/obj/.vs daha önce takip edildiyse `git rm -r --cached` ile temizle (commit atmadan önce kontrol)
3. Best practice temizliği: ContactController okunup incelenecek (e-posta/SMTP ayarları ayara taşınacak), model doğrulama, hata sayfası
4. Tasarım: kırmızı/beyaz/siyah tanıtım ön yüzü (Anasayfa, Hizmetler, Biz Kimiz, Galeri, İletişim)
5. PWA: manifest, service worker, ikonlar
6. Pilates tabloları: müşteri, paket, ders, rezervasyon, ayarlar
7. Bildirimler (push + e-posta), sonra yönetici ayarları
8. Canlıya geçiş: SSL (Let's Encrypt), www kaydı, canlı veritabanı şifresini değiştir (eski şifre git geçmişinde); SSL sonrası çerez `SecurePolicy = Always` + `UseHttpsRedirection`/`UseHsts`; canlıda Admin rolü ve ilk yönetici nasıl oluşturulacak karar ver (seed şu an sadece Development); çıkış (`cikis-yap`) GET yerine POST yapılmalı

## Kullanıcı notları
- Bilgisayar yavaş (i3-4130, 8 GB RAM): Visual Studio ağır, gerekirse VS Code veya komut satırı derleme
- Kullanıcı C#, .NET Core, MSSQL, HTML/CSS biliyor; adım adım, sade anlatım istiyor
- Önemli kararlarda ve ücretli servislerde önce sorulacak
