using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class AboutController : Controller
    {
        [Route("hakkimizda")]
        public IActionResult Index()
        {
            return View();
        }

        [Route("serkan-salihoglu")]
        public IActionResult SerkanSalihoglu()
        {
            return View();
        }

        [Route("elif-salihoglu")]
        public IActionResult Elifsalihoglu()
        {
            return View();
        }

        [Route("beyza-nur-dalan")]
        public IActionResult BeyzaNurDALAN()
        {
            return View();
        }

    }
}
