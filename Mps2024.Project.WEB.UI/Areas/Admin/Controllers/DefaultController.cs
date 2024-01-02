using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    //[AllowAnonymous]
    [Authorize]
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

        [Route("cikis-yap")]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Default");
        }
        [Route("yetki-kontrol")]
        public async Task<IActionResult> AccessDenied(string ReturnUrl)
        {
            ViewBag.message = "Erişmek istediğiniz sayfaya yetkiniz bulunmamaktadır.";
            return View();
        }

    }
}
