namespace Mps2024.Project.WEB.UI.Areas.Admin.Models
{
    /// <summary>Panelde görsel alanı: adres kutusu + önizleme + "dosya seç" (panel-icerik.js yükler).</summary>
    public record GorselAlaniModel(string Name, string? Value, string Label, string? Hint = null, string? Id = null);

    /// <summary>Blog yazısı formu (panel/blog/...).</summary>
    public class BlogFormModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? Summary { get; set; }
        public string? ContentHtml { get; set; }
        public string? CoverImageUrl { get; set; }
        public string? CoverImageAlt { get; set; }
        public int? BlogCategoryId { get; set; }
        public bool IsPublished { get; set; }
        /// <summary>Stüdyo saatiyle yayın tarihi (datetime-local).</summary>
        public DateTime? PublishedAt { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }

        /// <summary>Kayıtlı yazının şu anki adresi (önizleme bağlantısı için).</summary>
        public string? SavedSlug { get; set; }
    }
}
