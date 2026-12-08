using Mps2024.Project.WEB.UI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.WEB.UI.Services;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Galeri fotoğrafları: yükle, sırala, gizle, sil.</summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class PanelGalleryController : PanelControllerBase
    {
        private readonly IGalleryService _galeri;
        private readonly GorselYukleyici _yukleyici;

        public PanelGalleryController(IGalleryService galeri, GorselYukleyici yukleyici)
        {
            _galeri = galeri;
            _yukleyici = yukleyici;
        }

        [HttpGet("panel/galeri")]
        public async Task<IActionResult> Index()
        {
            return View(await _galeri.GetAllAsync(false));
        }

        /// <summary>Tek fotoğraf yükler ve galerinin sonuna ekler (sayfa birden çok dosyayı sırayla gönderir).</summary>
        [HttpPost("panel/galeri/yukle")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
        public async Task<IActionResult> Yukle(IFormFile? dosya)
        {
            var (url, hata) = await _yukleyici.KaydetAsync(dosya);
            if (url == null) return BadRequest(new { hata });
            var sonuc = _galeri.Add(url, null);
            if (!sonuc.Success)
            {
                _yukleyici.Sil(url);
                return BadRequest(new { hata = sonuc.Message });
            }
            return Json(new { url, id = sonuc.Id });
        }

        [HttpPost("panel/galeri/{id:int}/guncelle")]
        [ValidateAntiForgeryToken]
        public IActionResult Guncelle(int id, string? alt, bool isWide, bool isActive)
        {
            Bildir(_galeri.Update(id, alt, isWide, isActive));
            return Redirect(Url.Action(nameof(Index)) + "#foto-" + id);
        }

        [HttpPost("panel/galeri/{id:int}/tasi")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tasi(int id, int yon)
        {
            var sonuc = await _galeri.MoveAsync(id, yon);
            if (!sonuc.Success) Bildir(sonuc);
            return Redirect(Url.Action(nameof(Index)) + "#foto-" + id);
        }

        [HttpPost("panel/galeri/{id:int}/sil")]
        [ValidateAntiForgeryToken]
        public IActionResult Sil(int id)
        {
            var foto = _galeri.GetById(id);
            var sonuc = _galeri.Delete(id);
            // Yalnız panelden yüklenmiş (/uploads/) dosya diskten silinir
            if (sonuc.Success && foto != null) _yukleyici.Sil(foto.Url);
            Bildir(sonuc);
            return RedirectToAction(nameof(Index));
        }
    }
}
