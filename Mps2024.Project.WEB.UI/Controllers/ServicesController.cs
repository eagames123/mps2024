using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>Ders sayfaları. Hepsi Views/Services/Ders.cshtml ile çizilir; metinler panelden (İçerik).</summary>
    public class ServicesController : Controller
    {
        [Route("hizmetlerimiz")]
        public IActionResult Index() => View();

        [Route("aletli-pilates")]
        public IActionResult AletliPilates() => View("Ders", (object)"aletli");

        [Route("mat-pilates")]
        public IActionResult MatPilates() => View("Ders", (object)"mat");

        [Route("grup-pilates")]
        public IActionResult GrupPilates() => View("Ders", (object)"grup");

        [Route("fonksiyonel-egzersiz")]
        public IActionResult FonksiyonelEgzersiz() => View("Ders", (object)"fonksiyonel");

        [Route("kisisel-antrenman")]
        public IActionResult KisiselAntrenman() => View("Ders", (object)"kisisel");
    }
}
