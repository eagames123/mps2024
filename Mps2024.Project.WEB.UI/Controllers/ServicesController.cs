using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class ServicesController : Controller
    {
        [Route("hizmetlerimiz")]
        public IActionResult Index()
        {
            return View();
        }

        [Route("fonksiyonel-egzersiz")]
        public IActionResult FonksiyonelEgzersiz()
        {
            return View();
        }

        [Route("aletli-pilates")]
        public IActionResult AletliPilates()
        {
            return View();
        }

        [Route("mat-pilates")]
        public IActionResult MatPilates()
        {
            return View();
        }

        [Route("kisisel-antrenman")]
        public IActionResult KisiselAntrenman()
        {
            return View();
        }

        [Route("grup-pilates")]
        public IActionResult GrupPilates()
        {
            return View();
        }

    }
}
