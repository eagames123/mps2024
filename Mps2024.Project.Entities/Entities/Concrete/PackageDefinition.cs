using Mps2024.Core.Entities;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Satılan paket türü (şablon). Örn. "8 ders aletli pilates, 60 gün geçerli".
    /// Fiyat yalnızca panelde görünür; sitede fiyat gösterilmiyor (7 Ara 2026 kararı).
    /// </summary>
    public class PackageDefinition : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>Boşsa paket her ders türünde kullanılabilir.</summary>
        public ClassType? ClassType { get; set; }
        public int LessonCount { get; set; }
        public int ValidityDays { get; set; }
        public decimal? Price { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }
}
