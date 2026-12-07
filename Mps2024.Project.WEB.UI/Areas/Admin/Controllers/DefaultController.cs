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

        // Rolü olmayan, giriş yapmış kullanıcı buraya düşer; sonsuz yönlendirme olmasın diye açık
        [AllowAnonymous]
        [Route("yetki-kontrol")]
        public IActionResult AccessDenied(string ReturnUrl)
        {
            ViewBag.message = "Erişmek istediğiniz sayfaya yetkiniz bulunmamaktadır.";
            return View();
        }

    }
}
