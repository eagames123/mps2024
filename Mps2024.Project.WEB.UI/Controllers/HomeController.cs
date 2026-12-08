using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.WEB.UI.Models;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class HomeController(ILogger<HomeController> logger) : Controller
    {
        [Route("")]
        public IActionResult Index()
        {
            return View();
        }

        // Eski şablondan kalan boş "Privacy" sayfası: KVKK aydınlatma metnine yönlendirilir
        public IActionResult Privacy()
        {
            return RedirectToActionPermanent(nameof(Aydinlatma));
        }

        [Route("kvkk-aydinlatma-metni")]
        public IActionResult Aydinlatma()
        {
            return View();
        }

        [Route("cerez-politikasi")]
        public IActionResult Cerez()
        {
            return View();
        }

        /// <summary>Sıkça sorulan sorular (metin panelden: İçerik > Sıkça sorulan sorular).</summary>
        [Route("sss")]
        public IActionResult Sss()
        {
            return View("Bilgi", (object)"sss");
        }

        /// <summary>İlk kez gelecekler için rehber (metin panelden: İçerik > İlk dersiniz).</summary>
        [Route("ilk-dersiniz")]
        public IActionResult IlkDers()
        {
            return View("Bilgi", (object)"ilkders");
        }

        /// <summary>Sağlık verileri açık rıza metni (yazdırılabilir imza formu).</summary>
        [Route("acik-riza-metni")]
        public IActionResult AcikRiza()
        {
            return View();
        }

        /// <summary>
        /// Hata sayfası. /hata → beklenmeyen hata (500), /hata/404 → sayfa bulunamadı vb.
        /// Program.cs'te UseExceptionHandler ve UseStatusCodePagesWithReExecute buraya yönlendirir.
        /// </summary>
        [Route("hata/{statusCode:int?}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? statusCode = null)
        {
            var code = statusCode ?? StatusCodes.Status500InternalServerError;

            if (code >= 500)
            {
                var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
                if (exception?.Error != null)
                {
                    logger.LogError(exception.Error, "Beklenmeyen hata: {Path}", exception.Path);
                }
            }

            Response.StatusCode = code;
            return View(new ErrorViewModel
            {
                StatusCode = code,
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
