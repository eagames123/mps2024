using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Results
{
    /// <summary>Müşteri paketi + kullanılan/kalan ders bilgisi (panelde ve müşteri ekranında gösterilir).</summary>
    public class CustomerPackageSummary
    {
        public CustomerPackage Package { get; init; } = null!;
        public int UsedLessons { get; init; }
        /// <summary>Planlanmamış (henüz bir derse yazılmamış) ders sayısı. Yeni kayıt/plan bundan düşer.</summary>
        public int RemainingLessons => Math.Max(0, Package.TotalLessons - UsedLessons);
        /// <summary>Paketten düşen ama henüz yapılmamış (ileri tarihli) dersler.</summary>
        public int UpcomingLessons { get; init; }
        /// <summary>Müşterinin yapacağı ders sayısı = planlanmamış + ileri tarihli planlı dersler (bildirimler buna göre).</summary>
        public int LessonsLeft => Math.Max(0, Package.TotalLessons - UsedLessons + UpcomingLessons);
        /// <summary>Yapılmış (tarihi geçmiş) ders sayısı.</summary>
        public int DoneLessons => Math.Max(0, UsedLessons - UpcomingLessons);
        public bool IsExpired => Package.EndDate.Date < StudioClock.Today;
        public bool IsUsable => !Package.IsCancelled && !IsExpired && RemainingLessons > 0;
    }

    /// <summary>Ders seansı + dolu/boş yer bilgisi.</summary>
    public class ClassSessionSummary
    {
        public ClassSession Session { get; init; } = null!;
        /// <summary>İptal edilmemiş rezervasyonlar.</summary>
        public List<Reservation> ActiveReservations { get; init; } = new();
        public int FreeSpots => Math.Max(0, Session.Capacity - ActiveReservations.Count);
        public bool IsFull => FreeSpots == 0;
    }
}

namespace Mps2024.Project.Business.Results
{
    using Mps2024.Project.Entities.Entities.Enums;

    /// <summary>Bir paketin içindeki tek ders: kaçıncı ders, tarihi, durumu.</summary>
    public class PackageLesson
    {
        public int ReservationId { get; init; }
        public int CustomerPackageId { get; init; }
        public int ClassSessionId { get; init; }
        /// <summary>Paketteki sırası (1'den başlar; iptal edilip düşmeyen kayıtlar sayılmaz).</summary>
        public int Number { get; set; }
        public DateTime StartTime { get; init; }
        public int DurationMinutes { get; init; }
        public ClassType ClassType { get; init; }
        public int? InstructorId { get; init; }
        public string? InstructorName { get; init; }
        public ReservationStatus Status { get; init; }
        public bool DeductsLesson { get; init; }
        public bool IsPast => StartTime <= StudioClock.Now;
    }

    /// <summary>Aynı saatle çakışan ders (uyarı için).</summary>
    public class SessionConflict
    {
        public int SessionId { get; init; }
        public DateTime StartTime { get; init; }
        public int DurationMinutes { get; init; }
        public ClassType ClassType { get; init; }
        public string? InstructorName { get; init; }
        /// <summary>Çakışan derste aynı müşteri zaten kayıtlı (müşteri aynı anda iki derste olamaz).</summary>
        public bool SameCustomer { get; init; }
    }

    /// <summary>Planlanacak tek ders (önizleme).</summary>
    public class LessonPlanItem
    {
        public DateTime StartTime { get; init; }
        /// <summary>Aynı saatte aynı tür ve eğitmenle boş yeri olan ders varsa müşteri oraya eklenir.</summary>
        public int? ExistingSessionId { get; init; }
        public List<SessionConflict> Conflicts { get; init; } = new();
    }

    /// <summary>
    /// Çakışma kontrollü işlem sonucu. NeedsConfirmation: aynı saatte başka ders var, kullanıcı onaylarsa yine yapılır.
    /// </summary>
    public class ScheduleCheckResult
    {
        public bool Success { get; init; }
        public bool NeedsConfirmation { get; init; }
        public string Message { get; init; } = string.Empty;
        public List<LessonPlanItem> Items { get; init; } = new();
        public List<SessionConflict> Conflicts => Items.SelectMany(i => i.Conflicts).GroupBy(c => c.SessionId).Select(g => g.First()).OrderBy(c => c.StartTime).ToList();

        public static ScheduleCheckResult Ok(string message, List<LessonPlanItem>? items = null) => new() { Success = true, Message = message, Items = items ?? new() };
        public static ScheduleCheckResult Fail(string message, List<LessonPlanItem>? items = null) => new() { Success = false, Message = message, Items = items ?? new() };
        public static ScheduleCheckResult Confirm(string message, List<LessonPlanItem> items) => new() { NeedsConfirmation = true, Message = message, Items = items };
        public OperationResult ToOperationResult() => Success ? OperationResult.Ok(Message) : OperationResult.Fail(Message);
    }

    /// <summary>Müşteriye birden çok ders planlama isteği (panel > müşteri > Ders planla).</summary>
    public class LessonPlanRequest
    {
        public int CustomerId { get; set; }
        public int CustomerPackageId { get; set; }
        public ClassType ClassType { get; set; }
        public int? InstructorId { get; set; }
        public DateTime StartDate { get; set; }
        public TimeSpan Time { get; set; }
        /// <summary>Haftanın hangi günleri (boşsa yalnız başlangıç gününün haftanın günü).</summary>
        public List<DayOfWeek> Days { get; set; } = new();
        public int Count { get; set; }
        public int DurationMinutes { get; set; }
        public int Capacity { get; set; }
        /// <summary>Özel ders: sitede ve üye "Ayırt" listesinde görünmez.</summary>
        public bool IsPrivate { get; set; } = true;
        public string? Note { get; set; }
    }
}
