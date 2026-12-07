using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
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

        [AllowAnonymous]
        [Route("cikis-yap")]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Default");
        }

        // Yetkisi olmayan (örn. üye girişi yapmış müşteri) panel sayfasına gelirse "yetkiniz yok" yerine
        // doğrudan yönetici giriş sayfasına gider; giriş yapınca istediği sayfaya döner
        [AllowAnonymous]
        [Route("yetki-kontrol")]
        public IActionResult AccessDenied(string? ReturnUrl)
        {
            var donus = !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : null;
            return RedirectToAction("SignIn", "Login", new { area = "Admin", returnUrl = donus });
        }

    }
}
