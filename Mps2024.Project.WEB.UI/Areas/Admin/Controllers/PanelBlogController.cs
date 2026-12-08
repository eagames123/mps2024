using Mps2024.Project.WEB.UI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Blog yazıları ve kategorileri.</summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class PanelBlogController : PanelControllerBase
    {
        private readonly IBlogService _blog;

        public PanelBlogController(IBlogService blog)
        {
            _blog = blog;
        }

        [HttpGet("panel/blog")]
        public async Task<IActionResult> Index()
        {
            ViewBag.Kategoriler = await _blog.GetCategoriesAsync();
            return View(await _blog.GetPanelListAsync());
        }

        [HttpGet("panel/blog/yeni")]
        public async Task<IActionResult> New()
        {
            ViewBag.Kategoriler = await _blog.GetCategoriesAsync();
            return View("Form", new BlogFormModel { PublishedAt = StudioClock.Now, IsPublished = false });
        }

        [HttpGet("panel/blog/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var p = _blog.GetById(id);
            if (p == null) return NotFound();
            ViewBag.Kategoriler = await _blog.GetCategoriesAsync();
            ViewBag.Gorunur = _blog.IsVisible(p);
            return View("Form", new BlogFormModel
            {
                Id = p.id,
                Title = p.Title,
                Slug = p.Slug,
                SavedSlug = p.Slug,
                Summary = p.Summary,
                ContentHtml = p.ContentHtml,
                CoverImageUrl = p.CoverImageUrl,
                CoverImageAlt = p.CoverImageAlt,
                BlogCategoryId = p.BlogCategoryId,
                IsPublished = p.IsPublished,
                PublishedAt = p.PublishedAt,
                SeoTitle = p.SeoTitle,
                SeoDescription = p.SeoDescription
            });
        }

        [HttpPost("panel/blog/kaydet")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(BlogFormModel model)
        {
            var sonuc = _blog.Save(new BlogPost
            {
                id = model.Id,
                Title = model.Title ?? "",
                Slug = model.Slug ?? "",
                Summary = model.Summary,
                ContentHtml = model.ContentHtml ?? "",
                CoverImageUrl = model.CoverImageUrl,
                CoverImageAlt = model.CoverImageAlt,
                BlogCategoryId = model.BlogCategoryId,
                IsPublished = model.IsPublished,
                PublishedAt = model.PublishedAt ?? default,
                SeoTitle = model.SeoTitle,
                SeoDescription = model.SeoDescription
            });
            if (!sonuc.Success)
            {
                Hata(sonuc.Message);
                ViewBag.Kategoriler = await _blog.GetCategoriesAsync();
                return View("Form", model);
            }
            Bildir(sonuc);
            return RedirectToAction(nameof(Edit), new { id = sonuc.Id });
        }

        [HttpPost("panel/blog/{id:int}/sil")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            Bildir(_blog.Delete(id));
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("panel/blog/kategori")]
        [ValidateAntiForgeryToken]
        public IActionResult SaveCategory(int id, string? name)
        {
            Bildir(_blog.SaveCategory(id, name));
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("panel/blog/kategori/{id:int}/sil")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteCategory(int id)
        {
            Bildir(_blog.DeleteCategory(id));
            return RedirectToAction(nameof(Index));
        }
    }
}
