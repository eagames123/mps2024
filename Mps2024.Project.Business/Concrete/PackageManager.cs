using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Concrete
{
    public class PackageManager : IPackageService
    {
        private readonly IPackageDefinitionDal _definitionDal;
        private readonly ICustomerPackageDal _packageDal;
        private readonly IReservationDal _reservationDal;
        private readonly ICustomerDal _customerDal;

        public PackageManager(IPackageDefinitionDal definitionDal, ICustomerPackageDal packageDal, IReservationDal reservationDal, ICustomerDal customerDal)
        {
            _definitionDal = definitionDal;
            _packageDal = packageDal;
            _reservationDal = reservationDal;
            _customerDal = customerDal;
        }

        public async Task<List<PackageDefinition>> GetDefinitionsAsync(bool onlyActive = false)
        {
            var list = onlyActive ? await _definitionDal.GetAllAsync(x => x.IsActive) : await _definitionDal.GetAllAsync();
            return list.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToList();
        }

        public PackageDefinition? GetDefinition(int id) => _definitionDal.Get(x => x.id == id);

        public OperationResult AddDefinition(PackageDefinition definition)
        {
            var hata = ValidateDefinition(definition);
            if (hata != null) return OperationResult.Fail(hata);
            definition.id = 0;
            definition.Name = definition.Name.Trim();
            _definitionDal.Add(definition);
            return OperationResult.Ok("Paket tanımı eklendi.", definition.id);
        }

        public OperationResult UpdateDefinition(PackageDefinition definition)
        {
            var existing = _definitionDal.Get(x => x.id == definition.id);
            if (existing == null) return OperationResult.Fail("Paket tanımı bulunamadı.");
            var hata = ValidateDefinition(definition);
            if (hata != null) return OperationResult.Fail(hata);

            // Daha önce satılmış paketler etkilenmez (satış anındaki bilgiler CustomerPackage'da)
            existing.Name = definition.Name.Trim();
            existing.ClassType = definition.ClassType;
            existing.LessonCount = definition.LessonCount;
            existing.ValidityDays = definition.ValidityDays;
            existing.Price = definition.Price;
            existing.IsActive = definition.IsActive;
            existing.SortOrder = definition.SortOrder;
            _definitionDal.Update(existing);
            return OperationResult.Ok("Paket tanımı güncellendi.", existing.id);
        }

        public List<CustomerPackageSummary> GetCustomerPackages(int customerId)
        {
            var packages = _packageDal.Query()
                .Where(x => x.CustomerId == customerId)
                .OrderByDescending(x => x.EndDate).ThenByDescending(x => x.id)
                .ToList();
            return Ozet(packages);
        }

        public CustomerPackageSummary? GetCustomerPackage(int customerPackageId)
        {
            var p = _packageDal.Query().FirstOrDefault(x => x.id == customerPackageId);
            return p == null ? null : Ozet(new List<CustomerPackage> { p })[0];
        }

        public OperationResult SellPackage(int customerId, int packageDefinitionId, DateTime startDate, decimal? paidAmount, string? note)
        {
            var customer = _customerDal.Query().FirstOrDefault(x => x.id == customerId);
            if (customer == null) return OperationResult.Fail("Müşteri bulunamadı.");
            if (!customer.IsActive) return OperationResult.Fail("Pasif müşteriye paket satılamaz. Önce müşteriyi aktif yapın.");

            var def = _definitionDal.Query().FirstOrDefault(x => x.id == packageDefinitionId);
            if (def == null) return OperationResult.Fail("Paket tanımı bulunamadı.");
            if (!def.IsActive) return OperationResult.Fail("Bu paket artık satışta değil.");
            if (paidAmount is < 0m) return OperationResult.Fail("Ödenen tutar eksi olamaz.");

            var start = startDate.Date;
            var package = new CustomerPackage
            {
                CustomerId = customerId,
                PackageDefinitionId = def.id,
                Name = def.Name,
                ClassType = def.ClassType,
                TotalLessons = def.LessonCount,
                StartDate = start,
                EndDate = start.AddDays(def.ValidityDays - 1),
                PaidAmount = paidAmount,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedAt = StudioClock.Now
            };
            _packageDal.Add(package);
            return OperationResult.Ok($"Paket tanımlandı: {def.LessonCount} ders, son gün {package.EndDate:dd.MM.yyyy}.", package.id);
        }

        public OperationResult CancelPackage(int customerPackageId)
        {
            var p = _packageDal.Get(x => x.id == customerPackageId);
            if (p == null) return OperationResult.Fail("Paket bulunamadı.");
            if (p.IsCancelled) return OperationResult.Fail("Paket zaten iptal edilmiş.");
            p.IsCancelled = true;
            _packageDal.Update(p);
            return OperationResult.Ok("Paket iptal edildi.", p.id);
        }

        public OperationResult ChangeEndDate(int customerPackageId, DateTime newEndDate)
        {
            var p = _packageDal.Get(x => x.id == customerPackageId);
            if (p == null) return OperationResult.Fail("Paket bulunamadı.");
            if (newEndDate.Date < p.StartDate.Date) return OperationResult.Fail("Bitiş tarihi başlangıçtan önce olamaz.");
            p.EndDate = newEndDate.Date;
            _packageDal.Update(p);
            return OperationResult.Ok($"Paketin son günü {p.EndDate:dd.MM.yyyy} oldu.", p.id);
        }

        public CustomerPackageSummary? FindUsablePackage(int customerId, ClassType classType, DateTime lessonDate)
        {
            var day = lessonDate.Date;
            var candidates = _packageDal.Query()
                .Where(x => x.CustomerId == customerId && !x.IsCancelled
                            && x.StartDate <= day && x.EndDate >= day
                            && (x.ClassType == null || x.ClassType == classType))
                .OrderBy(x => x.EndDate).ThenBy(x => x.id)
                .ToList();
            if (candidates.Count == 0) return null;

            var used = UsedCounts(candidates.Select(p => p.id).ToList());
            // Önce ders türüne özel paket, sonra her türde geçen paket; bitişi en yakın olan önce kullanılır
            return candidates
                .Select(p => new CustomerPackageSummary { Package = p, UsedLessons = used.TryGetValue(p.id, out var u) ? u : 0 })
                .Where(s => s.Package.TotalLessons - s.UsedLessons > 0)
                .OrderBy(s => s.Package.ClassType == null ? 1 : 0)
                .ThenBy(s => s.Package.EndDate)
                .FirstOrDefault();
        }

        public HashSet<int> GetBookableSessionIds(IEnumerable<CustomerPackageSummary> packages, IEnumerable<ClassSessionSummary> sessions)
        {
            var usable = packages.Where(p => p.IsUsable).ToList();
            if (usable.Count == 0) return new HashSet<int>();
            return sessions
                .Where(s => !s.IsFull && !s.Session.IsPrivate && !s.Session.ShowAsFull && usable.Any(p =>
                    (p.Package.ClassType == null || p.Package.ClassType == s.Session.ClassType)
                    && s.Session.StartTime.Date >= p.Package.StartDate && s.Session.StartTime.Date <= p.Package.EndDate))
                .Select(s => s.Session.id)
                .ToHashSet();
        }

        public Dictionary<int, CustomerPackageSummary> GetCurrentPackages(IEnumerable<int> customerIds)
        {
            var ids = customerIds.Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<int, CustomerPackageSummary>();
            var packages = _packageDal.Query().Where(x => ids.Contains(x.CustomerId) && !x.IsCancelled).ToList();
            return Ozet(packages)
                .GroupBy(s => s.Package.CustomerId)
                .ToDictionary(g => g.Key, g =>
                    g.Where(s => s.IsUsable).OrderBy(s => s.Package.EndDate).FirstOrDefault()
                    ?? g.OrderByDescending(s => s.Package.EndDate).ThenByDescending(s => s.Package.id).First());
        }

        public int GetUsedLessons(int customerPackageId)
        {
            return _reservationDal.Query().Count(r => r.CustomerPackageId == customerPackageId && r.DeductsLesson);
        }

        public List<CustomerPackageSummary> GetEndingSoon(int days, int maxRemaining)
        {
            var today = StudioClock.Today;
            var packages = _packageDal.Query()
                .Where(x => !x.IsCancelled && x.EndDate >= today && x.StartDate <= today)
                .ToList();
            var customerIds = packages.Select(p => p.CustomerId).Distinct().ToList();
            var customers = _customerDal.Query()
                .Where(c => customerIds.Contains(c.id))
                .ToDictionary(c => c.id);
            foreach (var p in packages) p.Customer = customers.TryGetValue(p.CustomerId, out var c) ? c : null;
            // Planlı (ileri tarihli) dersler de "yapılacak" sayılır: tüm dersleri planlanmış paket hemen "bitti" görünmesin
            return Ozet(packages)
                .Where(s => s.Package.EndDate <= today.AddDays(days) || s.LessonsLeft <= maxRemaining)
                .OrderBy(s => s.Package.EndDate)
                .ToList();
        }

        /// <summary>Paketlere kullanılan ve ileri tarihli ders sayılarını ekler (iki sorgu).</summary>
        private List<CustomerPackageSummary> Ozet(List<CustomerPackage> packages)
        {
            var ids = packages.Select(p => p.id).ToList();
            var used = UsedCounts(ids);
            var upcoming = UpcomingCounts(ids);
            return packages.Select(p => new CustomerPackageSummary
            {
                Package = p,
                UsedLessons = used.TryGetValue(p.id, out var u) ? u : 0,
                UpcomingLessons = upcoming.TryGetValue(p.id, out var f) ? f : 0
            }).ToList();
        }

        private Dictionary<int, int> UpcomingCounts(List<int> packageIds)
        {
            if (packageIds.Count == 0) return new Dictionary<int, int>();
            var now = StudioClock.Now;
            return _reservationDal.Query()
                .Where(r => r.CustomerPackageId != null && packageIds.Contains(r.CustomerPackageId.Value) && r.DeductsLesson
                            && r.Status != ReservationStatus.Cancelled && r.ClassSession!.StartTime > now)
                .GroupBy(r => r.CustomerPackageId!.Value)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionary(x => x.Key, x => x.Count);
        }

        private Dictionary<int, int> UsedCounts(List<int> packageIds)
        {
            if (packageIds.Count == 0) return new Dictionary<int, int>();
            return _reservationDal.Query()
                .Where(r => r.CustomerPackageId != null && packageIds.Contains(r.CustomerPackageId.Value) && r.DeductsLesson)
                .GroupBy(r => r.CustomerPackageId!.Value)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionary(x => x.Key, x => x.Count);
        }

        private static string? ValidateDefinition(PackageDefinition d)
        {
            if (string.IsNullOrWhiteSpace(d.Name)) return "Paket adı boş olamaz.";
            if (d.LessonCount is < 1 or > 500) return "Ders sayısı 1 ile 500 arasında olmalı.";
            if (d.ValidityDays is < 1 or > 1000) return "Geçerlilik 1 ile 1000 gün arasında olmalı.";
            if (d.Price is < 0m) return "Fiyat eksi olamaz.";
            return null;
        }
    }
}
