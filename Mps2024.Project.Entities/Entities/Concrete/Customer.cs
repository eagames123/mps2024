using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Stüdyo müşterisi. Yönetici panelden kaydeder; müşteri isterse kendi hesabıyla (AppUser) giriş yapar.
    /// KVKK: Boy, kilo ve sağlık notu özel nitelikli veridir; yalnızca HealthConsentGiven = true iken tutulur
    /// (kural CustomerManager'da). Rıza geri alınınca bu alanlar silinir.
    /// </summary>
    public class Customer : BaseEntity
    {
        /// <summary>Müşterinin giriş hesabı (varsa). Hesap açılmadan da müşteri kaydı olabilir.</summary>
        public int? AppUserId { get; set; }
        public AppUser? AppUser { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Address { get; set; }

        // --- Sağlık verileri (yalnızca açık rıza ile) ---
        public int? HeightCm { get; set; }
        public decimal? WeightKg { get; set; }
        public string? HealthNote { get; set; }

        // --- KVKK kayıtları ---
        /// <summary>Aydınlatma metninin müşteriye bildirildiği tarih.</summary>
        public DateTime? KvkkInformedAt { get; set; }
        /// <summary>Sağlık verileri için açık rıza var mı?</summary>
        public bool HealthConsentGiven { get; set; }
        public DateTime? HealthConsentAt { get; set; }
        /// <summary>Onaylanan açık rıza metninin sürümü (örn. "1").</summary>
        public string? HealthConsentVersion { get; set; }
        /// <summary>Rıza nasıl alındı: "Islak imza", "Müşteri paneli" vb.</summary>
        public string? HealthConsentMethod { get; set; }
        public DateTime? HealthConsentRevokedAt { get; set; }

        /// <summary>Yönetici notu (sağlık bilgisi yazılmamalı; onun için HealthNote var).</summary>
        public string? AdminNote { get; set; }

        /// <summary>Müşteriyle ilgilenen (sorumlu) eğitmen. Eğitmen rolü yalnız kendi müşterilerini düzenleyebilir.</summary>
        public int? InstructorId { get; set; }
        public Instructor? Instructor { get; set; }

        public bool IsActive { get; set; } = true;
        /// <summary>Ders hatırlatma / kayıt / iptal / paket e-postaları (müşteri Hesabım'dan kapatabilir).</summary>
        public bool EmailNotifications { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public ICollection<CustomerPackage> Packages { get; set; } = new List<CustomerPackage>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
