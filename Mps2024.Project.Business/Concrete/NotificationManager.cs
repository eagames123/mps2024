using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Concrete
{
    public class NotificationManager : INotificationService
    {
        private readonly IPushSubscriptionDal _subs;
        private readonly INotificationLogDal _logs;
        private readonly IReservationDal _reservations;
        private readonly ICustomerDal _customers;

        public NotificationManager(IPushSubscriptionDal subs, INotificationLogDal logs, IReservationDal reservations, ICustomerDal customers)
        {
            _subs = subs;
            _logs = logs;
            _reservations = reservations;
            _customers = customers;
        }

        public OperationResult Subscribe(int appUserId, string endpoint, string p256dh, string auth, string? userAgent)
        {
            endpoint = (endpoint ?? "").Trim();
            if (!endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || endpoint.Length > 800
                || string.IsNullOrWhiteSpace(p256dh) || p256dh.Length > 200
                || string.IsNullOrWhiteSpace(auth) || auth.Length > 100)
                return OperationResult.Fail("Bildirim aboneliği geçersiz.");

            userAgent = userAgent is { Length: > 300 } ? userAgent[..300] : userAgent;
            var mevcut = _subs.GetById(x => x.Endpoint == endpoint);
            if (mevcut != null)
            {
                // Aynı cihaz başka hesapla açılmış olabilir: abonelik son giriş yapan hesaba geçer
                mevcut.AppUserId = appUserId;
                mevcut.P256dh = p256dh;
                mevcut.Auth = auth;
                mevcut.UserAgent = userAgent;
                _subs.Update(mevcut);
                return OperationResult.Ok("Bildirimler açık.", mevcut.id);
            }

            var yeni = new PushSubscription
            {
                AppUserId = appUserId,
                Endpoint = endpoint,
                P256dh = p256dh,
                Auth = auth,
                UserAgent = userAgent,
                CreatedAt = StudioClock.Now
            };
            _subs.Add(yeni);
            return OperationResult.Ok("Bildirimler açıldı.", yeni.id);
        }

        public void Unsubscribe(int appUserId, string endpoint)
        {
            var s = _subs.GetById(x => x.Endpoint == endpoint && x.AppUserId == appUserId);
            if (s != null) _subs.Delete(s);
        }

        public void RemoveEndpoint(string endpoint)
        {
            var s = _subs.GetById(x => x.Endpoint == endpoint);
            if (s != null) _subs.Delete(s);
        }

        public List<PushSubscription> GetSubscriptions(IReadOnlyCollection<int> appUserIds)
        {
            if (appUserIds.Count == 0) return new();
            return _subs.GetAllQeuryable().AsNoTracking().Where(x => appUserIds.Contains(x.AppUserId)).ToList();
        }

        public int CountSubscriptions(int appUserId) =>
            _subs.GetAllQeuryable().Count(x => x.AppUserId == appUserId);

        public bool TryMarkSent(string key)
        {
            if (_logs.GetAllQeuryable().Any(x => x.Key == key)) return false;
            try
            {
                _logs.Add(new NotificationLog { Key = key, CreatedAt = StudioClock.Now });
                return true;
            }
            catch (DbUpdateException)
            {
                return false; // aynı anda başka bir istek kaydetti
            }
        }

        public void CleanupLogs(DateTime olderThan)
        {
            var eski = _logs.GetAllQeuryable().Where(x => x.CreatedAt < olderThan).Take(500).ToList();
            foreach (var l in eski) _logs.Delete(l);
        }

        public NotificationTarget? GetReservation(int reservationId) =>
            Projeksiyon(_reservations.GetAllQeuryable().Where(r => r.id == reservationId)).FirstOrDefault();

        public List<NotificationTarget> GetActiveReservations(int sessionId) =>
            Projeksiyon(_reservations.GetAllQeuryable()
                .Where(r => r.ClassSessionId == sessionId && r.Status != ReservationStatus.Cancelled)).ToList();

        public List<NotificationTarget> GetReservationsStarting(DateTime from, DateTime to) =>
            Projeksiyon(_reservations.GetAllQeuryable()
                .Where(r => r.Status == ReservationStatus.Reserved
                            && !r.ClassSession!.IsCancelled
                            && r.Customer!.IsActive
                            && r.ClassSession.StartTime >= from && r.ClassSession.StartTime <= to)).ToList();

        public OperationResult SetEmailNotifications(int customerId, bool enabled)
        {
            var c = _customers.GetById(x => x.id == customerId);
            if (c == null) return OperationResult.Fail("Müşteri bulunamadı.");
            c.EmailNotifications = enabled;
            c.UpdatedAt = StudioClock.Now;
            _customers.Update(c);
            return OperationResult.Ok(enabled ? "E-posta bildirimleri açıldı." : "E-posta bildirimleri kapatıldı.", c.id);
        }

        private static IQueryable<NotificationTarget> Projeksiyon(IQueryable<Reservation> q) =>
            q.AsNoTracking().Select(r => new NotificationTarget
            {
                ReservationId = r.id,
                ReservationCreatedAt = r.CreatedAt,
                CustomerPackageId = r.CustomerPackageId,
                DeductsLesson = r.DeductsLesson,
                CustomerId = r.CustomerId,
                FullName = r.Customer!.FullName,
                Email = r.Customer.Email,
                EmailNotifications = r.Customer.EmailNotifications,
                AppUserId = r.Customer.AppUserId,
                SessionId = r.ClassSessionId,
                ClassType = r.ClassSession!.ClassType,
                StartTime = r.ClassSession.StartTime,
                DurationMinutes = r.ClassSession.DurationMinutes,
                InstructorName = r.ClassSession.Instructor != null ? r.ClassSession.Instructor.FullName : null
            });
    }
}
