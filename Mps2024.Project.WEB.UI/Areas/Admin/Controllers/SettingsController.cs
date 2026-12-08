using Mps2024.Project.WEB.UI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Stüdyo ayarları: varsayılan kapasite/süre, müşteri kendi kaydı/iptali, veri sorumlusu (unvan, adres vb.).</summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class SettingsController : PanelControllerBase
    {
        private readonly IStudioSettingService _settings;

        public SettingsController(IStudioSettingService settings)
        {
            _settings = settings;
        }

        [HttpGet("panel/ayarlar")]
        public async Task<IActionResult> Index()
        {
            return View(await _settings.GetAllAsync());
        }

        [HttpPost("panel/ayarlar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(Dictionary<string, string?> degerler)
        {
            var mevcut = await _settings.GetAllAsync();
            var anahtarlar = mevcut.Select(x => x.Key).ToHashSet();
            foreach (var (key, value) in degerler)
            {
                // Yalnız tanımlı ayarlar değiştirilebilir; formdan yeni anahtar eklenemez
                if (!anahtarlar.Contains(key)) continue;
                _settings.Set(key, (value ?? string.Empty).Trim());
            }
            Bildir(OperationResult.Ok("Ayarlar kaydedildi."));
            return RedirectToAction(nameof(Index));
        }
    }
}
