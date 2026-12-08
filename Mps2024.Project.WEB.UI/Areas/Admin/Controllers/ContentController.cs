using Mps2024.Project.WEB.UI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Content;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Site metinleri ve görselleri (SiteContentCatalog'daki bölümler).</summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class ContentController : PanelControllerBase
    {
        private readonly ISiteContentService _icerik;

        public ContentController(ISiteContentService icerik)
        {
            _icerik = icerik;
        }

        [HttpGet("panel/icerik")]
        public IActionResult Index()
        {
            ViewBag.Degisen = SiteContentCatalog.Groups.ToDictionary(g => g.Id, g => _icerik.GetSaved(g).Count);
            return View(SiteContentCatalog.Groups);
        }

        [HttpGet("panel/icerik/{id}")]
        public IActionResult Edit(string id)
        {
            var grup = SiteContentCatalog.FindGroup(id);
            if (grup == null) return NotFound();
            ViewBag.Kayitli = _icerik.GetSaved(grup);
            ViewBag.Degerler = grup.Fields.ToDictionary(f => f.Key, f => _icerik.Metin(f.Key));
            return View(grup);
        }

        [HttpPost("panel/icerik/{id}")]
        [ValidateAntiForgeryToken]
        public IActionResult Save(string id)
        {
            var grup = SiteContentCatalog.FindGroup(id);
            if (grup == null) return NotFound();
            // Alan adları anahtarın kendisi (ör. "home.hero.baslik"); model bağlama yerine formdan doğrudan okunur
            var degerler = grup.Fields.ToDictionary(f => f.Key, f => (string?)Request.Form[f.Key].ToString());
            var sonuc = _icerik.SaveGroup(id, degerler);
            if (!sonuc.Success)
            {
                Hata(sonuc.Message);
                ViewBag.Kayitli = _icerik.GetSaved(grup);
                ViewBag.Degerler = degerler.ToDictionary(x => x.Key, x => x.Value ?? "");
                return View("Edit", grup);
            }
            Bildir(sonuc);
            return RedirectToAction(nameof(Edit), new { id });
        }
    }
}
