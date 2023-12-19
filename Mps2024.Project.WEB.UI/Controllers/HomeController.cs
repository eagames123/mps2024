using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.WEB.UI.Models;
using System.Diagnostics;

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

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
