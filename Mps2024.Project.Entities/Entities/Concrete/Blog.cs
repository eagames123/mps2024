using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>Blog kategorisi (ör. "Pilates rehberi", "Sağlık").</summary>
    public class BlogCategory : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>Adreste kullanılan kısa ad: /blog?kategori=pilates-rehberi</summary>
        public string Slug { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }

    /// <summary>Blog yazısı. Sitede yalnız IsPublished ve yayın tarihi gelmiş olanlar görünür.</summary>
    public class BlogPost : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        /// <summary>Adres: /blog/{Slug}. Benzersiz.</summary>
        public string Slug { get; set; } = string.Empty;
        public string? Summary { get; set; }
        /// <summary>Kaydederken zararlı koda karşı temizlenmiş HTML.</summary>
        public string ContentHtml { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
        public string? CoverImageAlt { get; set; }

        public int? BlogCategoryId { get; set; }
        public BlogCategory? BlogCategory { get; set; }

        public bool IsPublished { get; set; }
        /// <summary>Stüdyo saatiyle (UTC+3) yayın tarihi; ileri tarihli yazı o saat gelince görünür.</summary>
        public DateTime PublishedAt { get; set; }

        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
