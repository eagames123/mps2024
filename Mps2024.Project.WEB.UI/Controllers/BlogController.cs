using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.WEB.UI.Data;
using Mps2024.Project.WEB.UI.Models;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>Blog: /blog (liste, ?kategori=..&amp;sayfa=..) ve /blog/{adres} (yazı). Yazılar panelden (Blog).</summary>
    public class BlogController : Controller
    {
        private const int SayfaBoyu = 9;
        private readonly IBlogService _blog;

        public BlogController(IBlogService blog)
        {
            _blog = blog;
        }

        [Route("blog")]
        public async Task<IActionResult> Index(string? kategori, int sayfa = 1)
        {
            var kategoriler = await _blog.GetCategoriesAsync();
            var secili = string.IsNullOrEmpty(kategori) ? null : kategoriler.FirstOrDefault(k => k.Slug == kategori);
            if (!string.IsNullOrEmpty(kategori) && secili == null) return NotFound();

            sayfa = Math.Max(1, sayfa);
            var (yazilar, toplam) = await _blog.GetPublishedPageAsync(secili?.id, sayfa, SayfaBoyu);
            var sayfaSayisi = Math.Max(1, (int)Math.Ceiling(toplam / (double)SayfaBoyu));
            if (sayfa > sayfaSayisi) return NotFound();

            return View(new BlogListModel(yazilar, kategoriler, secili, sayfa, sayfaSayisi));
        }

        [Route("blog/{adres}")]
        public async Task<IActionResult> Detail(string adres, string? onizleme = null)
        {
            // Taslak / ileri tarihli yazıyı yalnız yönetici önizleyebilir.
            // Panel bağlantıları ?onizleme=1 kullanır; bool parametre "1"i okumadığı için metin olarak alınıyor.
            var onizlemeIstendi = onizleme == "1" || string.Equals(onizleme, "true", StringComparison.OrdinalIgnoreCase);
            var yonetici = User.IsInRole(AppRoles.Admin);
            var yazi = await _blog.GetBySlugAsync(adres, preview: onizlemeIstendi && yonetici);
            if (yazi == null) return NotFound();

            var ilgili = _blog.IsVisible(yazi) ? await _blog.GetRelatedAsync(yazi, 3) : new();
            return View(new BlogDetailModel(yazi, ilgili, !_blog.IsVisible(yazi)));
        }
    }
}
