using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.WEB.UI.Models
{
    public record BlogListModel(List<BlogPost> Posts, List<BlogCategory> Categories, BlogCategory? Selected, int Page, int PageCount);

    /// <summary>IsPreview: yazı sitede henüz görünmüyor (taslak / ileri tarihli), yönetici önizliyor.</summary>
    public record BlogDetailModel(BlogPost Post, List<BlogPost> Related, bool IsPreview);
}
