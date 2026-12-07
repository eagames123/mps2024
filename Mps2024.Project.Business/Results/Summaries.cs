using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Results
{
    /// <summary>Müşteri paketi + kullanılan/kalan ders bilgisi (panelde ve müşteri ekranında gösterilir).</summary>
    public class CustomerPackageSummary
    {
        public CustomerPackage Package { get; init; } = null!;
        public int UsedLessons { get; init; }
        public int RemainingLessons => Math.Max(0, Package.TotalLessons - UsedLessons);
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
