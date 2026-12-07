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

        public IActionResult Privacy()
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
