using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Telefon/tarayıcı bildirimi (Web Push) aboneliği. Bir kullanıcının birden fazla cihazı olabilir.
    /// Tarayıcı aboneliği iptal ederse (gönderimde 404/410) kayıt silinir.
    /// </summary>
    public class PushSubscription : BaseEntity
    {
        public int AppUserId { get; set; }
        public string Endpoint { get; set; } = string.Empty;
        public string P256dh { get; set; } = string.Empty;
        public string Auth { get; set; } = string.Empty;
        public string? UserAgent { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Gönderilen zamanlanmış bildirimlerin kaydı (aynı hatırlatma iki kez gitmesin).
    /// Key örnekleri: "aksam:{rezervasyonId}:{yyyyMMddHHmm}", "paket-ders:{paketId}:{kalan}".
    /// </summary>
    public class NotificationLog : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
