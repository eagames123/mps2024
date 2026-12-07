# Canlıya geçiş rehberi (Marvel Pilates Studio)

Hosting: SmarterASP.NET · Alan adı: GüzelHost · Site: ASP.NET Core 8 + MSSQL.
Bu dosyada şifre yoktur. Şifreler yalnız sunucudaki `appsettings.Production.json` dosyasına yazılır.

---

## 0. Başlamadan önce (güvenlik)

- [ ] GitHub reposunu **private** yap (bir süre public kaldı).
- [ ] Canlı veritabanı şifresini **değiştir** (eski şifre git geçmişinde açık).
- [ ] `iletisim@marvelpilatesstudio.com` e-posta şifresini **değiştir** (eskisi git geçmişinde açık).
- [ ] Canlı veritabanında eski veri varsa hosting panelinden **yedek al**.

## 1. Hosting panelinde (SmarterASP)

- [ ] Site oluştur; .NET sürümü **ASP.NET Core 8** olsun.
- [ ] MSSQL veritabanı oluştur (ya da mevcut olanı kullan). Sunucu adresi, veritabanı adı, kullanıcı ve yeni şifreyi not et.
- [ ] Alan adını bağla: GüzelHost DNS'inde SmarterASP'in verdiği kayıtları gir (genelde `@` için A kaydı, `www` için CNAME/A).
- [ ] DNS oturunca SmarterASP panelinden **SSL (Let's Encrypt)** sertifikası al (hem `marvelpilatesstudio.com` hem `www.marvelpilatesstudio.com`).
- [ ] Varsa **"Always On" / uygulama havuzu boşta kapanma (Idle Timeout)** ayarını kapat. Yoksa 8. adımdaki uptime servisini kur. Site uyursa ders hatırlatmaları gitmez.
- [ ] Sitenin klasöründe `App_Data` ve `wwwroot\uploads` klasörlerine **yazma izni** ver (dosya yöneticisi > izinler). Giriş anahtarları ve panelden yüklenen görseller buraya yazılır.

## 2. Paketi hazırla (kendi bilgisayarında)

```
tools\canli-paket-hazirla.bat
```

Çıktılar:
- `publish\site\` → sunucuya yüklenecek dosyalar
- `publish\veritabani-guncelle.sql` → veritabanı betiği (gerekirse, 5. adım)

Pakette yerel ayar dosyaları ve bilgisayarında yüklediğin deneme görselleri **yoktur**.

## 3. Canlı ayar dosyasını hazırla

1. `tools\appsettings.Production.ornek.json` dosyasını kopyala, adını `appsettings.Production.json` yap.
2. `<...>` olan yerleri doldur:
   - **ConnectionStrings**: 1. adımdaki veritabanı bilgileri.
   - **Smtp:Password**: iletisim@ için yeni şifre.
   - **WebPush**: telefon bildirim anahtarları. `Mps2024.Project.WEB.UI` klasöründe şu komutu çalıştır, çıkan iki değeri kopyala:
     ```
     dotnet user-secrets list
     ```
     (`WebPush:PublicKey` ve `WebPush:PrivateKey`. Bu anahtarlar değişirse müşterilerin telefon bildirimleri kapanır, yeniden açmaları gerekir.)
   - **SeedAdmin**: ilk yönetici e-postası ve geçici şifre (yalnız canlıda hiç yönetici yoksa kullanılır).
   - **Site**: `HttpsZorunlu` ve `AnaAdreseYonlendir` şimdilik `false` kalsın (7. adım).
3. `_ACIKLAMA` ve `_NOT` satırları zararsızdır; istersen silebilirsin.
4. Bu dosyayı **repoya koyma** (zaten .gitignore'da).

## 4. Yükle

- FTP (ya da SmarterASP Web Deploy) ile `publish\site\` klasörünün **içindekileri** sitenin kök klasörüne yükle.
- `appsettings.Production.json` dosyasını da aynı klasöre yükle.
- Güncelleme yüklerken sunucudaki şunları **silme / üzerine yazma**: `appsettings.Production.json`, `wwwroot\uploads\`, `App_Data\`.
  (Web Deploy kullanıyorsan "hedefteki fazla dosyaları sil" seçeneği **kapalı** olmalı.)
- DLL "kullanımda" hatası alırsan: önce köke boş bir `app_offline.htm` dosyası yükle (site geçici olarak kapanır), dosyaları yükle, sonra `app_offline.htm`'i sil.

## 5. Veritabanı

İki yol var (şablonda 1. yol seçili):

1. **Otomatik** (`Veritabani:OtomatikGuncelle: true`): Site ilk açıldığında eksik tabloları kendisi kurar. Sonuç sitenin kayıtlarına yazılır.
2. **Elle** (`false`): `publish\veritabani-guncelle.sql` dosyasını SmarterASP'in SQL aracında ya da SSMS'te çalıştır. Betik daha önce uygulanmış adımları atlar; birden fazla kez çalıştırmak sorun çıkarmaz.

## 6. İlk açılış ve kontrol

- [ ] `http://<site-adresi>/saglik` → **ok** yazmalı.
- [ ] Anasayfa, Hizmetlerimiz, Blog, Ders programı açılıyor.
- [ ] `/giris-yap` ile SeedAdmin hesabıyla panele gir.
- [ ] **Hemen sonra** sunucudaki `appsettings.Production.json` içinde `SeedAdmin:Password` satırını sil ve kaydet.
- [ ] Panel > Ayarlar: resmi unvan, vergi bilgisi, adres (KVKK metinleri buradan okur).
- [ ] Panel > İçerik > İletişim bilgileri doğru mu?
- [ ] İletişim formundan deneme mesajı gönder; iletisim@ adresine geliyor mu?
- [ ] Bir müşteri kaydet, `/uye-girisi` ile kod iste; kod e-postası geliyor mu?
- [ ] Telefonda (Chrome ya da iPhone'da "Ana Ekrana Ekle" ile) Hesabım > Bildirimler > "Bu cihazda bildirimleri aç" > "Deneme gönder".

## 7. SSL çalışınca

`https://www.marvelpilatesstudio.com` sorunsuz açılıyorsa `appsettings.Production.json` dosyasında şunları değiştir:

```json
"Site": {
  "Url": "https://www.marvelpilatesstudio.com",
  "HttpsZorunlu": true,
  "AnaAdreseYonlendir": true
}
```

Sonra siteyi yeniden başlat (panelden "Recycle" ya da `web.config` dosyasını yeniden yükle).
- `HttpsZorunlu`: http istekleri https'e yönlenir; tüm çerezler yalnız https ile gider (HSTS).
- `AnaAdreseYonlendir`: `marvelpilatesstudio.com` ve SmarterASP'in geçici adresi `www`'ye yönlenir (`/saglik` hariç).

⚠️ SSL çalışmadan `HttpsZorunlu: true` yapma; site açılmaz.

## 8. Siteyi uyanık tutma (hosting "Always On" sunmuyorsa)

UptimeRobot gibi ücretsiz bir servis kur: her 5 dakikada `https://www.marvelpilatesstudio.com/saglik` adresini açsın. (Servise üye olmak senin kararın; adresten başka bilgi vermeye gerek yok.)

## 9. Google

- [ ] Google Search Console'a siteyi ekle ve `https://www.marvelpilatesstudio.com/sitemap.xml` adresini gönder.
- [ ] Google İşletme Profili'nde web sitesi adresini güncelle.

## Sorun giderme

- **HTTP 500.30 / site açılmıyor**: `web.config` içinde `stdoutLogEnabled="false"` değerini geçici olarak `true` yap; hata `logs\stdout_*.log` dosyasına yazılır. Sorun çözülünce yeniden `false` yap.
- **"ConnectionStrings:DefaultConnection ayarı bulunamadı"**: `appsettings.Production.json` dosyası sitenin kök klasöründe değil ya da adı yanlış.
- **Herkesin oturumu sık sık düşüyor**: `App_Data` klasörüne yazma izni yok (giriş anahtarları kaydedilemiyor).
- **Panelden görsel yüklenmiyor**: `wwwroot\uploads` klasörüne yazma izni yok.
- **E-posta gitmiyor**: `Smtp:Password` yanlış ya da hosting 587 portunu engelliyor. Sitenin kayıtlarında "e-posta gönderilemedi" satırına bak.

## Sonraki güncellemelerde

1. `tools\canli-paket-hazirla.bat`
2. `publish\site\` içeriğini yükle (4. adımdaki üç şeyi silmeden).
3. Otomatik güncelleme kapalıysa `publish\veritabani-guncelle.sql` betiğini çalıştır.
4. `/saglik` → ok.
