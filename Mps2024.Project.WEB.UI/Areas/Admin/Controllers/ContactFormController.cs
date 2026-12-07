using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Sitedeki iletişim formundan gelen mesajlar.</summary>
    [Authorize(Roles = AppRoles.Admin)]
    [Area("Admin")]
    public class ContactFormController : Controller
    {
        private readonly IContactFormService _contactFormService;

        public ContactFormController(IContactFormService contactFormService)
        {
            _contactFormService = contactFormService;
        }

        [Route("iletisim-formlari")]
        public async Task<IActionResult> Index()
        {
            return View(await _contactFormService.GetAll());
        }

        /// <summary>Mesajın tamamı; "E-posta ile yanıtla" yöneticinin kendi e-posta programını açar.</summary>
        [HttpGet("iletisim-formlari/{id:int}")]
        public async Task<IActionResult> Detail(int id)
        {
            var form = await _contactFormService.GetByIdAsync(id);
            return form == null ? NotFound() : View(form);
        }

        [HttpPost("iletisim-formu-sil")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteForm(int id)
        {
            var form = _contactFormService.GetById(id);
            if (form != null && _contactFormService.Delete(form) == 1)
                TempData["mesaj"] = "Mesaj silindi.";
            else
                TempData["hata"] = "Mesaj silinemedi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
