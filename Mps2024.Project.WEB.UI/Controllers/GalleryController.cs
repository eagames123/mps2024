using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class GalleryController : Controller
    {
        [Route("galeri")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
