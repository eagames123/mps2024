using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class GalleryController : Controller
    {
        private readonly IGalleryService _galeri;

        public GalleryController(IGalleryService galeri)
        {
            _galeri = galeri;
        }

        [Route("galeri")]
        public async Task<IActionResult> Index()
        {
            return View(await _galeri.GetAllAsync(onlyActive: true));
        }
    }
}
