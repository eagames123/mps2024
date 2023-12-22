using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    //[AllowAnonymous]
    [Authorize]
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
        public IActionResult CreateMail()
        {
            return View();
        }

    }
}
