using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Content;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class SiteContentManager : ISiteContentService
    {
        // Site metinleri her sayfada okunur: veritabanına her seferinde gidilmez, kayıtta yenilenir.
        // (Tek sunucu için yeterli; birden fazla sunucuya geçilirse dağıtık önbellek gerekir.)
        private static volatile Dictionary<string, string>? _onbellek;
        private static readonly object _kilit = new();

        private readonly ISiteContentDal _dal;

        public SiteContentManager(ISiteContentDal dal)
        {
            _dal = dal;
        }

        private Dictionary<string, string> Kayitlar()
        {
            var c = _onbellek;
            if (c != null) return c;
            lock (_kilit)
            {
                if (_onbellek != null) return _onbellek;
                try
                {
                    _onbellek = _dal.GetAllQeuryable().ToList().ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
                    return _onbellek;
                }
                catch
                {
                    // Veritabanına ulaşılamazsa (ör. hata sayfası çizilirken) varsayılan metinler gösterilir; önbelleğe alınmaz
                    return new Dictionary<string, string>();
                }
            }
        }

        private static void Temizle()
        {
            lock (_kilit) { _onbellek = null; }
        }

        public string Metin(string key)
        {
            var alan = SiteContentCatalog.Find(key) ?? throw new ArgumentException($"Tanımsız site içeriği anahtarı: {key}", nameof(key));
            return Kayitlar().TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : alan.Default;
        }

        public string Html(string key) => Metin(key);

        public string TelefonHref() => SiteContentCatalog.TelHref(Metin("iletisim.telefon"));

        public IReadOnlyDictionary<string, string> GetSaved(ContentGroup group)
        {
            var hepsi = Kayitlar();
            return group.Fields.Where(f => hepsi.ContainsKey(f.Key)).ToDictionary(f => f.Key, f => hepsi[f.Key]);
        }

        public OperationResult SaveGroup(string groupId, IDictionary<string, string?> values)
        {
            var grup = SiteContentCatalog.FindGroup(groupId);
            if (grup == null) return OperationResult.Fail("Bölüm bulunamadı.");

            var hatalar = new List<string>();
            var yeni = new Dictionary<string, string?>();
            foreach (var alan in grup.Fields)
            {
                values.TryGetValue(alan.Key, out var ham);
                var (deger, hata) = Hazirla(alan, ham);
                if (hata != null) { hatalar.Add($"{alan.Label}: {hata}"); continue; }
                // Boş ya da varsayılanla aynı → kayıt tutulmaz (sitede varsayılan görünür)
                yeni[alan.Key] = string.IsNullOrEmpty(deger) || deger == alan.Default.Trim() ? null : deger;
            }
            if (hatalar.Count > 0) return OperationResult.Fail(string.Join(" ", hatalar));

            var anahtarlar = grup.Fields.Select(f => f.Key).ToList();
            var mevcut = _dal.GetAllQeuryable().Where(x => anahtarlar.Contains(x.Key)).ToList();
            var simdi = StudioClock.Now;
            foreach (var (key, deger) in yeni)
            {
                var kayit = mevcut.FirstOrDefault(x => x.Key == key);
                if (deger == null)
                {
                    if (kayit != null) _dal.Delete(kayit);
                }
                else if (kayit == null)
                {
                    _dal.Add(new SiteContent { Key = key, Value = deger, UpdatedAt = simdi });
                }
                else if (kayit.Value != deger)
                {
                    kayit.Value = deger;
                    kayit.UpdatedAt = simdi;
                    _dal.Update(kayit);
                }
            }
            Temizle();
            return OperationResult.Ok($"\"{grup.Name}\" kaydedildi. Değişiklikler sitede hemen görünür.");
        }

        private static (string Deger, string? Hata) Hazirla(ContentField alan, string? ham)
        {
            var d = (ham ?? string.Empty).Trim();
            switch (alan.Kind)
            {
                case ContentKind.Text:
                    d = string.Join(' ', d.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
                    break;
                case ContentKind.TextArea:
                    d = d.Replace("\r\n", "\n");
                    break;
                case ContentKind.Html:
                    d = HtmlCleaner.Clean(d);
                    break;
                case ContentKind.Image:
                    if (d.Length > 0 && !GorselAdresiUygun(d)) return (d, "görsel adresi \"/uploads/...\" ya da \"https://...\" olmalı.");
                    break;
                case ContentKind.Url:
                    if (d.Length > 0 && !d.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return (d, "adres https:// ile başlamalı.");
                    break;
            }
            if (d.Length > alan.MaxLength) return (d, $"en fazla {alan.MaxLength} karakter olabilir (şu an {d.Length}).");
            return (d, null);
        }

        /// <summary>Site içi ("/uploads/..") ya da https adresi.</summary>
        public static bool GorselAdresiUygun(string? url) =>
            !string.IsNullOrWhiteSpace(url)
            && ((url.StartsWith("/") && !url.StartsWith("//") && !url.Contains("..")) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            && !url.Any(char.IsWhiteSpace) && !url.Contains('"') && !url.Contains('<');
    }
}
