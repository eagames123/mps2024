using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class InstructorController : PanelControllerBase
    {
        private readonly IInstructorService _instructors;

        public InstructorController(IInstructorService instructors)
        {
            _instructors = instructors;
        }

        [HttpGet("panel/egitmenler")]
        public async Task<IActionResult> Index(int? id)
        {
            ViewBag.List = await _instructors.GetAllAsync();
            var form = new InstructorFormModel();
            if (id.HasValue)
            {
                var i = _instructors.GetById(id.Value);
                if (i == null) return NotFound();
                form = new InstructorFormModel { Id = i.id, FullName = i.FullName, Phone = i.Phone, IsActive = i.IsActive };
            }
            return View(form);
        }

        [HttpPost("panel/egitmenler")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(InstructorFormModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.List = await _instructors.GetAllAsync();
                return View("Index", model);
            }
            var i = new Instructor { id = model.Id, FullName = model.FullName, Phone = model.Phone, IsActive = model.IsActive };
            var sonuc = model.Id > 0 ? _instructors.Update(i) : _instructors.Add(i);
            Bildir(sonuc);
            return RedirectToAction(nameof(Index));
        }
    }
}
