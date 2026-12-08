using Mps2024.Project.WEB.UI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.WEB.UI.Services;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Panelde görsel yükleme (içerik alanları, blog kapağı, editör içi görseller). JSON döner.</summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class UploadController : PanelControllerBase
    {
        private readonly GorselYukleyici _yukleyici;

        public UploadController(GorselYukleyici yukleyici)
        {
            _yukleyici = yukleyici;
        }

        [HttpPost("panel/gorsel-yukle")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
        public async Task<IActionResult> Yukle(IFormFile? dosya)
        {
            var (url, hata) = await _yukleyici.KaydetAsync(dosya);
            return url == null ? BadRequest(new { hata }) : Json(new { url });
        }
    }
}
