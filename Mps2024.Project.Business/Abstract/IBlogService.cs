using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IBlogService
    {
        // --- Panel ---
        Task<List<BlogPost>> GetPanelListAsync();
        BlogPost? GetById(int id);
        /// <summary>id=0 ise yeni yazı. Adres boşsa başlıktan üretilir, başka yazıda varsa sonuna -2, -3 eklenir. İçerik temizlenir.</summary>
        OperationResult Save(BlogPost post);
        OperationResult Delete(int id);

        Task<List<BlogCategory>> GetCategoriesAsync();
        OperationResult SaveCategory(int id, string? name);
        /// <summary>Kategori silinir, yazıları kategorisiz kalır.</summary>
        OperationResult DeleteCategory(int id);

        // --- Site ---
        /// <summary>Yayında ve tarihi gelmiş yazılar; page 1'den başlar.</summary>
        Task<(List<BlogPost> Items, int Total)> GetPublishedPageAsync(int? categoryId, int page, int pageSize);
        /// <summary>preview=true ise taslak / ileri tarihli yazı da döner (yalnız yönetici önizlemesi için).</summary>
        Task<BlogPost?> GetBySlugAsync(string slug, bool preview);
        Task<List<BlogPost>> GetRelatedAsync(BlogPost post, int take);
        /// <summary>Yazının sitede görünüp görünmediği (yayında + tarihi gelmiş).</summary>
        bool IsVisible(BlogPost post);
    }
}
