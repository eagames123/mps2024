using Mps2024.Project.Business;

namespace Mps2024.Project.WEB.UI.Services
{
    /// <summary>
    /// Panelden yüklenen görselleri sitenin kendi klasörüne kaydeder: wwwroot/uploads/{yıl}/{ay}/{rastgele}.jpg
    /// Yalnız JPG, PNG, WEBP; en fazla 5 MB. Dosya türü uzantıdan değil dosyanın ilk baytlarından anlaşılır.
    /// Büyük fotoğraflar tarayıcıda (panel-icerik.js) yüklemeden önce küçültülür.
    /// </summary>
    public class GorselYukleyici
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        private const string Klasor = "uploads";

        private readonly IWebHostEnvironment _env;
        private readonly ILogger<GorselYukleyici> _log;

        public GorselYukleyici(IWebHostEnvironment env, ILogger<GorselYukleyici> log)
        {
            _env = env;
            _log = log;
        }

        public async Task<(string? Url, string? Hata)> KaydetAsync(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0) return (null, "Dosya seçilmedi.");
            if (dosya.Length > MaxBytes) return (null, "Görsel en fazla 5 MB olabilir.");

            var bas = new byte[12];
            await using (var s = dosya.OpenReadStream())
            {
                var okunan = await s.ReadAtLeastAsync(bas, bas.Length, throwOnEndOfStream: false);
                if (okunan < bas.Length) return (null, "Dosya okunamadı.");
            }
            var uzanti = Tur(bas);
            if (uzanti == null) return (null, "Yalnız JPG, PNG ve WEBP görseller yüklenebilir.");

            var simdi = StudioClock.Now;
            var yil = simdi.ToString("yyyy");
            var ay = simdi.ToString("MM");
            var dizin = Path.Combine(_env.WebRootPath, Klasor, yil, ay);
            Directory.CreateDirectory(dizin);
            var ad = Guid.NewGuid().ToString("N")[..16] + uzanti;

            await using (var hedef = new FileStream(Path.Combine(dizin, ad), FileMode.CreateNew))
            {
                await dosya.CopyToAsync(hedef);
            }
            return ($"/{Klasor}/{yil}/{ay}/{ad}", null);
        }

        /// <summary>Yalnız /uploads/ altındaki dosyayı siler (eski şablon görsellerine dokunmaz).</summary>
        public void Sil(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith($"/{Klasor}/") || url.Contains("..")) return;
            try
            {
                var yol = Path.Combine(_env.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(yol)) File.Delete(yol);
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Görsel silinemedi: {Url}", url);
            }
        }

        private static string? Tur(byte[] b)
        {
            if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
            if (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return ".webp";
            return null;
        }
    }
}
