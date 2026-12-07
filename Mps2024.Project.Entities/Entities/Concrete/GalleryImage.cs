using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>Galeri sayfasındaki fotoğraf. Sıra küçükten büyüğe.</summary>
    public class GalleryImage : BaseEntity
    {
        /// <summary>"/uploads/2026/12/abc.jpg" gibi site içi adres.</summary>
        public string Url { get; set; } = string.Empty;
        /// <summary>Görme engelliler ve arama motorları için kısa açıklama.</summary>
        public string? Alt { get; set; }
        public int SortOrder { get; set; }
        /// <summary>Galeride iki sütun genişliğinde gösterilsin mi?</summary>
        public bool IsWide { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }
}
