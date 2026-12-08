using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Concrete
{
    public class ReservationManager : IReservationService
    {
        private readonly IReservationDal _reservationDal;
        private readonly IClassSessionDal _sessionDal;
        private readonly ICustomerDal _customerDal;
        private readonly IPackageService _packages;
        private readonly IStudioSettingService _settings;

        public ReservationManager(IReservationDal reservationDal, IClassSessionDal sessionDal, ICustomerDal customerDal,
            IPackageService packages, IStudioSettingService settings)
        {
            _reservationDal = reservationDal;
            _sessionDal = sessionDal;
            _customerDal = customerDal;
            _packages = packages;
            _settings = settings;
        }

        public OperationResult Book(int sessionId, int customerId, int? customerPackageId = null, bool byCustomer = false, bool withoutPackage = false)
        {
            var now = StudioClock.Now;

            var session = _sessionDal.Query().FirstOrDefault(x => x.id == sessionId);
            if (session == null || session.IsCancelled) return OperationResult.Fail("Ders bulunamadı veya iptal edilmiş.");

            if (byCustomer)
            {
                if (!_settings.GetBool(StudioSettingKeys.CustomerSelfBooking, true))
                    return OperationResult.Fail("Ders kaydı şu an yalnızca stüdyo üzerinden yapılıyor. Lütfen bizi arayın.");
                if (session.StartTime <= now) return OperationResult.Fail("Başlamış veya geçmiş bir derse kayıt yapılamaz.");
                if (withoutPackage) return OperationResult.Fail("Paketsiz kayıt yalnızca stüdyo tarafından yapılabilir.");
                // Özel dersler ve sitede "Dolu" gösterilen dersler üyenin kendi kaydına kapalı
                if (session.IsPrivate || session.ShowAsFull) return OperationResult.Fail("Bu ders kayda açık değil. Bilgi için lütfen bizi arayın.");
            }

            var customer = _customerDal.Query().FirstOrDefault(x => x.id == customerId);
            if (customer == null) return OperationResult.Fail("Müşteri bulunamadı.");
            if (!customer.IsActive) return OperationResult.Fail("Müşteri pasif durumda.");

            var existing = _reservationDal.Get(r => r.ClassSessionId == sessionId && r.CustomerId == customerId);
            if (existing != null && existing.Status != ReservationStatus.Cancelled)
                return OperationResult.Fail("Bu derse zaten kayıtlı.");

            var active = _reservationDal.Query()
                .Count(r => r.ClassSessionId == sessionId && r.Status != ReservationStatus.Cancelled);
            if (active >= session.Capacity) return OperationResult.Fail("Bu derste boş yer kalmadı.");

            int? packageId = null;
            var deducts = false;
            var remainingAfter = (int?)null;
            if (!withoutPackage)
            {
                CustomerPackageSummary? pkg;
                if (customerPackageId.HasValue)
                {
                    pkg = _packages.GetCustomerPackage(customerPackageId.Value);
                    if (pkg == null || pkg.Package.CustomerId != customerId) return OperationResult.Fail("Paket bulunamadı.");
                    if (pkg.Package.IsCancelled) return OperationResult.Fail("Bu paket iptal edilmiş.");
                    if (session.StartTime.Date < pkg.Package.StartDate.Date || session.StartTime.Date > pkg.Package.EndDate.Date)
                        return OperationResult.Fail($"Ders tarihi paketin geçerlilik süresi dışında ({pkg.Package.StartDate:dd.MM.yyyy} - {pkg.Package.EndDate:dd.MM.yyyy}).");
                    if (pkg.Package.ClassType.HasValue && pkg.Package.ClassType != session.ClassType)
                        return OperationResult.Fail("Bu paket bu ders türü için geçerli değil.");
                    if (pkg.RemainingLessons <= 0) return OperationResult.Fail("Bu pakette kalan ders yok.");
                }
                else
                {
                    pkg = _packages.FindUsablePackage(customerId, session.ClassType, session.StartTime);
                    if (pkg == null)
                        return OperationResult.Fail(byCustomer
                            ? "Bu ders için geçerli paketiniz veya kalan dersiniz yok. Paket için stüdyoyla iletişime geçin."
                            : "Müşterinin bu ders için geçerli paketi veya kalan dersi yok.");
                }
                packageId = pkg.Package.id;
                deducts = true;
                remainingAfter = pkg.RemainingLessons - 1;
            }

            if (existing != null)
            {
                // Daha önce iptal edilmiş kayıt yeniden açılır (aynı derse tek kayıt kuralı)
                existing.Status = ReservationStatus.Reserved;
                existing.CustomerPackageId = packageId;
                existing.DeductsLesson = deducts;
                existing.CancelledAt = null;
                existing.CancelledBy = null;
                existing.CreatedAt = now;
                _reservationDal.Update(existing);
            }
            else
            {
                existing = new Reservation
                {
                    ClassSessionId = sessionId,
                    CustomerId = customerId,
                    CustomerPackageId = packageId,
                    Status = ReservationStatus.Reserved,
                    DeductsLesson = deducts,
                    CreatedAt = now
                };
                _reservationDal.Add(existing);
            }

            var mesaj = $"Kayıt yapıldı: {session.StartTime:dd.MM.yyyy HH:mm}.";
            if (remainingAfter.HasValue) mesaj += $" Pakette kalan ders: {remainingAfter.Value}.";
            else mesaj += " (Paketten düşmeyen kayıt.)";
            return OperationResult.Ok(mesaj, existing.id);
        }

        public OperationResult Cancel(int reservationId, bool deductLesson, bool byCustomer = false)
        {
            var r = _reservationDal.Get(x => x.id == reservationId);
            if (r == null) return OperationResult.Fail("Kayıt bulunamadı.");
            if (r.Status == ReservationStatus.Cancelled) return OperationResult.Fail("Kayıt zaten iptal edilmiş.");

            var now = StudioClock.Now;
            if (byCustomer)
            {
                if (!_settings.GetBool(StudioSettingKeys.CustomerSelfCancel, false))
                    return OperationResult.Fail("İptal için lütfen stüdyoyu arayın.");
                var start = _sessionDal.Query().Where(s => s.id == r.ClassSessionId).Select(s => s.StartTime).FirstOrDefault();
                if (start <= now) return OperationResult.Fail("Başlamış veya geçmiş bir ders iptal edilemez.");
                // Müşteri iptalinde ders şimdilik düşmez; yönetici isterse sonradan SetDeducts ile düşürür
                deductLesson = false;
            }

            r.Status = ReservationStatus.Cancelled;
            r.DeductsLesson = deductLesson && r.CustomerPackageId != null;
            r.CancelledAt = now;
            r.CancelledBy = byCustomer ? "Müşteri" : "Yönetici";
            _reservationDal.Update(r);
            return OperationResult.Ok(r.DeductsLesson ? "Kayıt iptal edildi; ders paketten düştü." : "Kayıt iptal edildi; ders pakete geri eklendi.", r.id);
        }

        public OperationResult SetStatus(int reservationId, ReservationStatus status)
        {
            if (status == ReservationStatus.Cancelled) return OperationResult.Fail("İptal için iptal işlemini kullanın.");
            var r = _reservationDal.Get(x => x.id == reservationId);
            if (r == null) return OperationResult.Fail("Kayıt bulunamadı.");
            if (r.Status == ReservationStatus.Cancelled) return OperationResult.Fail("İptal edilmiş kayıt için yoklama alınamaz; önce yeniden kayıt yapın.");

            r.Status = status;
            _reservationDal.Update(r);
            return OperationResult.Ok(status switch
            {
                ReservationStatus.Attended => "Geldi olarak işaretlendi.",
                ReservationStatus.NoShow => "Gelmedi olarak işaretlendi.",
                _ => "Yoklama geri alındı."
            }, r.id);
        }

        public OperationResult SetDeducts(int reservationId, bool deductsLesson)
        {
            var r = _reservationDal.Get(x => x.id == reservationId);
            if (r == null) return OperationResult.Fail("Kayıt bulunamadı.");
            if (deductsLesson && r.CustomerPackageId == null) return OperationResult.Fail("Bu kayıt bir pakete bağlı değil.");
            r.DeductsLesson = deductsLesson;
            _reservationDal.Update(r);
            return OperationResult.Ok(deductsLesson ? "Ders paketten düşecek." : "Ders paketten düşmeyecek.", r.id);
        }

        public async Task<List<Reservation>> GetCustomerReservationsAsync(int customerId)
        {
            return await _reservationDal.GetByCustomerWithSessionAsync(customerId);
        }
    }
}
