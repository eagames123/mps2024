using Microsoft.AspNetCore.Mvc;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class PartialViewController : Controller
    {
        public IActionResult Hizmetlerimiz()
        {
            return PartialView();
        }
    }
}
