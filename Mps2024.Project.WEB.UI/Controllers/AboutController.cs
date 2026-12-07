using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>Hakkımızda ve eğitmen sayfaları. Eğitmen sayfaları Views/About/Egitmen.cshtml ile çizilir; metinler panelden (İçerik).</summary>
    public class AboutController : Controller
    {
        [Route("hakkimizda")]
        public IActionResult Index() => View();

        [Route("serkan-salihoglu")]
        public IActionResult SerkanSalihoglu() => View("Egitmen", (object)"serkan");

        [Route("elif-salihoglu")]
        public IActionResult Elifsalihoglu() => View("Egitmen", (object)"elif");
    }
}
