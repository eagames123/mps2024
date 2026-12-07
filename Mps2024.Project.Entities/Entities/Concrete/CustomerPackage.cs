using Mps2024.Core.Entities;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Müşteriye satılan paket. Paket tanımı sonradan değişse bile satış anındaki bilgiler (ad, ders sayısı) burada kalır.
    /// Kalan ders = TotalLessons - (bu paketten düşen rezervasyonlar). Hesap PackageManager'da.
    /// </summary>
    public class CustomerPackage : BaseEntity
    {
        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public int? PackageDefinitionId { get; set; }
        public PackageDefinition? PackageDefinition { get; set; }

        public string Name { get; set; } = string.Empty;
        public ClassType? ClassType { get; set; }
        public int TotalLessons { get; set; }

        /// <summary>Paketin başladığı gün (saat kullanılmaz).</summary>
        public DateTime StartDate { get; set; }
        /// <summary>Paketin son geçerli günü (bu gün dahil).</summary>
        public DateTime EndDate { get; set; }

        public decimal? PaidAmount { get; set; }
        public string? Note { get; set; }

        /// <summary>Yönetici paketi iptal ettiyse (iade vb.) artık kullanılamaz.</summary>
        public bool IsCancelled { get; set; }
        public DateTime CreatedAt { get; set; }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
