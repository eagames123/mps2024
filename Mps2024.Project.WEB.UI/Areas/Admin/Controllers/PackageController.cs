using Mps2024.Project.WEB.UI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Satılan paket türleri (ders sayısı, geçerlilik, panelde görünen fiyat).</summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class PackageController : PanelControllerBase
    {
        private readonly IPackageService _packages;

        public PackageController(IPackageService packages)
        {
            _packages = packages;
        }

        [HttpGet("panel/paketler")]
        public async Task<IActionResult> Index(int? id)
        {
            ViewBag.List = await _packages.GetDefinitionsAsync();
            var form = new PackageDefinitionFormModel();
            if (id.HasValue)
            {
                var d = _packages.GetDefinition(id.Value);
                if (d == null) return NotFound();
                form = new PackageDefinitionFormModel
                {
                    Id = d.id, Name = d.Name, ClassType = d.ClassType, LessonCount = d.LessonCount,
                    ValidityDays = d.ValidityDays, Price = FormParse.Yaz(d.Price), IsActive = d.IsActive, SortOrder = d.SortOrder
                };
            }
            return View(form);
        }

        [HttpPost("panel/paketler")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(PackageDefinitionFormModel model)
        {
            if (!FormParse.TryDecimal(model.Price, out var fiyat))
                ModelState.AddModelError(nameof(model.Price), "Fiyatı sayı olarak yazın.");
            if (!ModelState.IsValid)
            {
                ViewBag.List = await _packages.GetDefinitionsAsync();
                return View("Index", model);
            }
            var d = new PackageDefinition
            {
                id = model.Id, Name = model.Name, ClassType = model.ClassType, LessonCount = model.LessonCount,
                ValidityDays = model.ValidityDays, Price = fiyat, IsActive = model.IsActive, SortOrder = model.SortOrder
            };
            var sonuc = model.Id > 0 ? _packages.UpdateDefinition(d) : _packages.AddDefinition(d);
            Bildir(sonuc);
            if (!sonuc.Success)
            {
                ViewBag.List = await _packages.GetDefinitionsAsync();
                return View("Index", model);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
