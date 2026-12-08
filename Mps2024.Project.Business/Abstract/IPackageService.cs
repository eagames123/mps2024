using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Abstract
{
    public interface IPackageService
    {
        // --- Paket tanımları (satılan paket türleri) ---
        Task<List<PackageDefinition>> GetDefinitionsAsync(bool onlyActive = false);
        PackageDefinition? GetDefinition(int id);
        OperationResult AddDefinition(PackageDefinition definition);
        OperationResult UpdateDefinition(PackageDefinition definition);

        // --- Müşteri paketleri ---
        /// <summary>Müşterinin paketleri; kullanılan/kalan ders ile, yeniden eskiye.</summary>
        List<CustomerPackageSummary> GetCustomerPackages(int customerId);
        CustomerPackageSummary? GetCustomerPackage(int customerPackageId);

        /// <summary>Tanımdaki paketi müşteriye satar. Bitiş = başlangıç + geçerlilik günü - 1.</summary>
        OperationResult SellPackage(int customerId, int packageDefinitionId, DateTime startDate, decimal? paidAmount, string? note);
        /// <summary>Paket iptal edilir (iade vb.). Yapılmış rezervasyonlar değişmez.</summary>
        OperationResult CancelPackage(int customerPackageId);
        /// <summary>Bitiş tarihini değiştirir (örn. tatil/sakatlık uzatması).</summary>
        OperationResult ChangeEndDate(int customerPackageId, DateTime newEndDate);

        /// <summary>Bu ders türü ve tarih için kullanılabilecek, bitişi en yakın paketi bulur (yoksa null).</summary>
        CustomerPackageSummary? FindUsablePackage(int customerId, ClassType classType, DateTime lessonDate);
        int GetUsedLessons(int customerPackageId);

        /// <summary>Müşteri listesi için: her müşterinin şu anki paketi (geçerli olanlardan bitişi en yakın; yoksa en son paket).</summary>
        Dictionary<int, CustomerPackageSummary> GetCurrentPackages(IEnumerable<int> customerIds);

        /// <summary>
        /// Müşterinin kayıt olabileceği dersler: boş yeri olan ve kullanılabilir paketlerinden en az biri
        /// hem ders türünü hem ders gününü kapsayan dersler (kayıtta FindUsablePackage ile aynı kural).
        /// Veritabanına gitmez; paketler GetCustomerPackages'tan verilir.
        /// </summary>
        HashSet<int> GetBookableSessionIds(IEnumerable<CustomerPackageSummary> packages, IEnumerable<ClassSessionSummary> sessions);

        /// <summary>Takip listesi: geçerli paketlerden süresi `days` gün içinde bitecek ya da kalan dersi `maxRemaining` veya daha az olanlar.</summary>
        List<CustomerPackageSummary> GetEndingSoon(int days, int maxRemaining);
    }
}
