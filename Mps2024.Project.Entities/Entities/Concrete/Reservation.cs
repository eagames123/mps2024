using Mps2024.Core.Entities;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Bir müşterinin bir derse kaydı. Aynı müşteri aynı derse bir kez kayıt olabilir.
    /// DeductsLesson: bu kayıt paketten bir ders düşürüyor mu? Kayıtta true; iptalde yönetici karar verir
    /// (iptal kuralı yok, 7 Ara 2026 kararı).
    /// </summary>
    public class Reservation : BaseEntity
    {
        public int ClassSessionId { get; set; }
        public ClassSession? ClassSession { get; set; }

        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        /// <summary>Dersin düştüğü paket.</summary>
        public int? CustomerPackageId { get; set; }
        public CustomerPackage? CustomerPackage { get; set; }

        public ReservationStatus Status { get; set; } = ReservationStatus.Reserved;
        public bool DeductsLesson { get; set; } = true;

        public DateTime CreatedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        /// <summary>"Müşteri" veya "Yönetici".</summary>
        public string? CancelledBy { get; set; }
        public string? Note { get; set; }
    }
}
