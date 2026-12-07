using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Panelden düzenlenen site metni / görseli (anahtar-değer). Anahtarların listesi ve varsayılan metinler:
    /// Business/Content/SiteContentCatalog.cs. Kayıt yoksa sitede varsayılan metin görünür.
    /// </summary>
    public class SiteContent : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
    }
}
