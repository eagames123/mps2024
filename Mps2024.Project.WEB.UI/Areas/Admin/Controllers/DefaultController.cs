using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    //[AllowAnonymous]
    [Authorize]
    [Area("Admin")]
    public class DefaultController : Controller
    {
        [Route("admin")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
