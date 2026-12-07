using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    [Area("Admin")]
    public class ContactFormController : Controller
    {

        readonly IContactFormService _contactFormService;
        public ContactFormController(IContactFormService contactFormService)
        {
            _contactFormService = contactFormService;
        }

        [Route("iletisim-formlari")]
        public async Task<IActionResult> Index()
        {
            List<ContactForm> list = await _contactFormService.GetAll();

            //IOrderedEnumerable<ContactForm> descList = list.OrderByDescending(x => x.id);

            return View(list);
        }

        [Route("iletisim-formugonder")]
        public async Task<IActionResult> AnswerMailPage(int id)
        {
            ContactForm? contactForm = await _contactFormService.GetByIdAsync(id);
            return View(contactForm);
        }

        [Route("iletisim-formu-sil-sayfasi")]
        public async Task<ActionResult> DeleteFormPage(int id)
        {
            ContactForm? contactForm = await _contactFormService.GetByIdAsync(id);
            return View(contactForm);
        }

        [Route("iletisim-formu-sil")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteForm(ContactForm contactForm)
        {
            int result = _contactFormService.Delete(contactForm);
            TempData["Delete"] = result == 0 ? "False" : "True";
            return result == 0 ? RedirectToAction("Index") : RedirectToAction("Index");
        }

        //[Route("iletisim-formu-sil/{id}")]
        //public IActionResult Delete(int id)
        //{
        //    var detail = _contactFormService.GetById(id);
        //    int result = _contactFormService.Delete(detail);
        //    return RedirectToAction("Index");
        //}

    }
}
