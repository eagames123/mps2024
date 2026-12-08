using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = AppRoles.Panel)]
    [Area("Admin")]
    public class DefaultController : Controller
    {

        private readonly SignInManager<AppUser> _signInManager;

        public DefaultController(SignInManager<AppUser> signInManager)
        {
            _signInManager = signInManager;
        }

        [Route("anasayfa-dashboard")]
        public IActionResult Index()
        {
            return View();
        }

        // Çıkış yalnız POST + CSRF ile (başka bir sitedeki bağlantı/resim kullanıcıyı panelden atamasın)
        [AllowAnonymous]
        [HttpPost("cikis-yap")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["PanelCikis"] = "1";
            return RedirectToAction("SignIn", "Login", new { area = "Admin" });
        }

        // Eski GET bağlantısı (yer imi vb.) çıkış yapmaz, panele yönlendirir
        [AllowAnonymous]
        [HttpGet("cikis-yap")]
        public IActionResult LogoutGet() => RedirectToAction("Index", "Default");

        // Yetkisi olmayan (örn. üye girişi yapmış müşteri) panel sayfasına gelirse "yetkiniz yok" yerine
        // doğrudan yönetici giriş sayfasına gider; giriş yapınca istediği sayfaya döner
        [AllowAnonymous]
        [Route("yetki-kontrol")]
        public IActionResult AccessDenied(string? ReturnUrl)
        {
            // Panele girmiş eğitmen yönetici sayfasını açmaya çalıştıysa: giriş sayfası yerine panelde mesaj
            if (User.IsInRole(AppRoles.Instructor))
            {
                TempData["hata"] = "Bu sayfa yalnız yöneticiye açık (site içeriği, paketler, eğitmenler, ayarlar, iletişim formları).";
                return RedirectToAction(nameof(Index));
            }
            var donus = !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : null;
            return RedirectToAction("SignIn", "Login", new { area = "Admin", returnUrl = donus });
        }

    }
}
