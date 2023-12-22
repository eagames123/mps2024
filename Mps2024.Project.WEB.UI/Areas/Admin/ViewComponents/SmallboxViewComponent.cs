using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;

namespace Mps2024.Project.WEB.UI.Areas.Admin.ViewComponents
{
    public class SmallboxViewComponent : ViewComponent
    {
        private readonly IContactFormService _contactFormService;

        public SmallboxViewComponent(IContactFormService contactFormService)
        {
            _contactFormService = contactFormService;
        }

        public IViewComponentResult Invoke()
        {
            int gelenMesajSayisi = _contactFormService.CountContactForm(contactForm: new ContactForm());
            SmallboxViewModel smallboxViewModel = new SmallboxViewModel()
            {
                GelenMesajSayisi = gelenMesajSayisi
            };
            return View(smallboxViewModel);
        }
    }
}
