using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Abstract
{
    /// <summary>Müşteriye toplu ders planlama, ders tarihini değiştirme ve saat çakışması kontrolü.</summary>
    public interface ILessonPlanService
    {
        /// <summary>
        /// [start, start+duration) ile çakışan, iptal edilmemiş dersler. excludeSessionIds: kontrol dışı (örn. düzenlenen ders).
        /// customerId verilirse müşterinin kayıtlı olduğu çakışan dersler SameCustomer = true işaretlenir.
        /// </summary>
        List<SessionConflict> FindConflicts(DateTime start, int durationMinutes, IEnumerable<int>? excludeSessionIds = null, int? customerId = null);

        /// <summary>Planı kontrol eder, oluşturmaz (tarihler, katılınacak mevcut dersler, çakışmalar).</summary>
        ScheduleCheckResult Preview(LessonPlanRequest request);

        /// <summary>Planı oluşturur. Çakışma varsa ve force = false ise hiçbir şey yapmadan onay ister.</summary>
        ScheduleCheckResult Create(LessonPlanRequest request, bool force);

        /// <summary>
        /// Bir kaydın tarih/saatini değiştirir. Özel derste tek kişi varsa dersin saati değişir; değilse müşteri
        /// yeni saatteki uygun derse (yoksa yeni özel derse) taşınır. Çakışma varsa ve force = false ise onay ister.
        /// </summary>
        ScheduleCheckResult MoveReservation(int reservationId, DateTime newStart, bool force);

        /// <summary>Paketlerin dersleri sırasıyla (kaçıncı ders), paket numarasına göre.</summary>
        Dictionary<int, List<PackageLesson>> GetPackageLessons(IEnumerable<int> customerPackageIds);

        /// <summary>Kayıt sahipliği (eğitmen yetkisi için): dersin eğitmeni ve müşterinin sorumlu eğitmeni.</summary>
        (int? SessionInstructorId, int? CustomerInstructorId, int CustomerId)? GetReservationOwners(int reservationId);
    }
}
