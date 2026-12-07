using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    /// <summary>
    /// Bildirimlerin veri tarafı: telefon abonelikleri, "gönderildi" kayıtları ve bildirim metni için ders/müşteri bilgisi.
    /// Gönderimin kendisi (e-posta, Web Push) WEB.UI/Services/Bildirim içinde.
    /// </summary>
    public interface INotificationService
    {
        OperationResult Subscribe(int appUserId, string endpoint, string p256dh, string auth, string? userAgent);
        void Unsubscribe(int appUserId, string endpoint);
        /// <summary>Tarayıcının iptal ettiği abonelik (gönderimde 404/410).</summary>
        void RemoveEndpoint(string endpoint);
        List<PushSubscription> GetSubscriptions(IReadOnlyCollection<int> appUserIds);
        int CountSubscriptions(int appUserId);

        /// <summary>Bu anahtarla daha önce gönderilmediyse kaydeder ve true döner (aynı bildirim iki kez gitmez).</summary>
        bool TryMarkSent(string key);
        void CleanupLogs(DateTime olderThan);

        NotificationTarget? GetReservation(int reservationId);
        /// <summary>Dersin iptal edilmemiş kayıtları (ders iptalinden ÖNCE çağrılmalı).</summary>
        List<NotificationTarget> GetActiveReservations(int sessionId);
        /// <summary>[from, to] aralığında başlayan, iptal edilmemiş derslerdeki "Kayıtlı" rezervasyonlar (aktif müşteriler).</summary>
        List<NotificationTarget> GetReservationsStarting(DateTime from, DateTime to);

        OperationResult SetEmailNotifications(int customerId, bool enabled);
    }
}
