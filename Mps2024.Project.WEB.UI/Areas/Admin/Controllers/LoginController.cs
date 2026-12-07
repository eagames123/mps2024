using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    // Herkese açık kayıt (kayit-ol) kapatıldı. Yeni kullanıcıyı ileride yönetici panelden ekleyecek.
    [AllowAnonymous]
    [Area("Admin")]
    public class LoginController : Controller
    {
        private const string WrongCredentialsMessage = "E-posta veya şifre yanlış.";

        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;

        public LoginController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return RedirectToAction("SignIn");
        }

        [Route("giris-yap")]
        [HttpGet]
        public IActionResult SignIn(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new UserLoginViewModel());
        }

        [Route("giris-yap")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignIn(UserLoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Kullanıcının var olup olmadığını belli etmemek için aynı mesaj
                ModelState.AddModelError(string.Empty, WrongCredentialsMessage);
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                TempData["Add"] = "True";
                return RedirectToAction("Index", "Default");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Çok sayıda hatalı deneme yapıldı. Hesap geçici olarak kilitlendi, birkaç dakika sonra tekrar deneyin.");
            }
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty, "Bu hesapla giriş yapılmasına izin verilmiyor. Yöneticiyle iletişime geçin.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, WrongCredentialsMessage);
            }

            return View(model);
        }
    }
}
