using System.ComponentModel.DataAnnotations;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Models
{
    public class CustomerFormModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad gerekli.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad en az 3 karakter olmalı.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon gerekli.")]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta gerekli (üye girişi kodu e-postaya gönderilir).")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }

        [StringLength(1000)]
        public string? AdminNote { get; set; }

        /// <summary>Aydınlatma metni müşteriye bildirildi (zorunlu).</summary>
        [Range(typeof(bool), "true", "true", ErrorMessage = "KVKK Aydınlatma Metni'nin müşteriye bildirildiğini işaretleyin.")]
        public bool KvkkInformed { get; set; } = true;

        /// <summary>Yalnız yeni kayıtta: sağlık verileri için açık rıza alındı.</summary>
        public bool HealthConsentGiven { get; set; }
        public string? HealthConsentMethod { get; set; } = "Islak imza";

        [Range(50, 250, ErrorMessage = "Boy 50 ile 250 cm arasında olmalı.")]
        public int? HeightCm { get; set; }
        /// <summary>Metin olarak alınır ("62,5" veya "62.5").</summary>
        public string? WeightKg { get; set; }
        [StringLength(2000)]
        public string? HealthNote { get; set; }

        /// <summary>Düzenlemede: müşterinin geçerli sağlık rızası var mı (yalnız gösterim).</summary>
        public bool HasHealthConsent { get; set; }
    }

    public class PackageDefinitionFormModel
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Paket adı gerekli.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        public ClassType? ClassType { get; set; }
        [Range(1, 500, ErrorMessage = "Ders sayısı 1 ile 500 arasında olmalı.")]
        public int LessonCount { get; set; } = 8;
        [Range(1, 1000, ErrorMessage = "Geçerlilik 1 ile 1000 gün arasında olmalı.")]
        public int ValidityDays { get; set; } = 60;
        public string? Price { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }

    public class InstructorFormModel
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Ad soyad gerekli.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;
        [StringLength(20)]
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class SessionFormModel
    {
        public int Id { get; set; }
        public ClassType ClassType { get; set; } = ClassType.AletliPilates;
        public int? InstructorId { get; set; }
        [Required(ErrorMessage = "Tarih gerekli.")]
        public DateTime? Date { get; set; }
        [Required(ErrorMessage = "Saat gerekli.")]
        public TimeSpan? Time { get; set; }
        public int DurationMinutes { get; set; }
        public int Capacity { get; set; }
        /// <summary>Kaç hafta tekrarlansın (1 = yalnız bu hafta).</summary>
        public int Weeks { get; set; } = 1;
        [StringLength(500)]
        public string? Note { get; set; }
    }

    public class CustomerDetailViewModel
    {
        public Customer Customer { get; init; } = null!;
        public List<CustomerPackageSummary> Packages { get; init; } = new();
        public List<Reservation> Reservations { get; init; } = new();
        public List<PackageDefinition> Definitions { get; init; } = new();
        public string CurrentConsentVersion { get; init; } = "1";
    }

    public class ScheduleViewModel
    {
        public DateTime WeekStart { get; init; }
        public List<ClassSessionSummary> Sessions { get; init; } = new();
        public List<Customer> Customers { get; init; } = new();
        public List<Instructor> Instructors { get; init; } = new();
        public SessionFormModel NewSession { get; init; } = new();
    }
}
