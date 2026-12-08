using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.WEB.UI.Models;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>
    /// Arama motorları için /sitemap.xml ve /robots.txt.
    /// Sabit sayfalar + ders/eğitmen sayfaları (SiteSayfalari) + yayındaki blog yazıları.
    /// Adresler isteğin geldiği alan adıyla oluşur (canlıda https://www.marvelpilatesstudio.com/...).
    /// </summary>
    public class SeoController : Controller
    {
        private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        private readonly IBlogService _blog;

        public SeoController(IBlogService blog)
        {
            _blog = blog;
        }

        [HttpGet("sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> Sitemap([FromServices] IStudioSettingService ayarlar, [FromServices] ISiteContentService icerik)
        {
            var adresler = new List<(string Yol, DateTime? Tarih)>
            {
                ("/", null), ("/hizmetlerimiz", null), ("/hakkimizda", null), ("/galeri", null),
                ("/blog", null), ("/iletisim", null), ("/sss", null), ("/ilk-dersiniz", null),
                ("/kvkk-aydinlatma-metni", null), ("/cerez-politikasi", null)
            };
            if (Services.SiteProgrami.SayfaVar(ayarlar, icerik)) adresler.Add(("/ders-programi", null));
            foreach (var d in SiteSayfalari.Dersler)
                adresler.Add((Url.Action(d.Action, "Services") ?? "", null));
            foreach (var e in SiteSayfalari.Egitmenler)
                adresler.Add((Url.Action(e.Action, "About") ?? "", null));

            var (yazilar, _) = await _blog.GetPublishedPageAsync(null, 1, 5000);
            foreach (var y in yazilar)
                adresler.Add(("/blog/" + y.Slug, y.PublishedAt));

            var kok = $"{Request.Scheme}://{Request.Host}";
            var xml = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement(Ns + "urlset",
                    adresler.Where(a => a.Yol.Length > 0).Select(a => new XElement(Ns + "url",
                        new XElement(Ns + "loc", kok + a.Yol),
                        a.Tarih.HasValue ? new XElement(Ns + "lastmod", a.Tarih.Value.ToString("yyyy-MM-dd")) : null))));

            return Content(xml.Declaration + "\n" + xml.Root, "application/xml", Encoding.UTF8);
        }

        [HttpGet("robots.txt")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Robots()
        {
            var kok = $"{Request.Scheme}://{Request.Host}";
            var metin = new StringBuilder()
                .AppendLine("User-agent: *")
                .AppendLine("Disallow: /panel/")
                .AppendLine("Disallow: /anasayfa-dashboard")
                .AppendLine("Disallow: /giris-yap")
                .AppendLine("Disallow: /uye-girisi")
                .AppendLine("Disallow: /hesabim")
                .AppendLine("Disallow: /hata")
                .AppendLine()
                .AppendLine($"Sitemap: {kok}/sitemap.xml")
                .ToString();
            return Content(metin, "text/plain", Encoding.UTF8);
        }
    }
}
