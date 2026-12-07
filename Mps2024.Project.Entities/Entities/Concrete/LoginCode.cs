using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>
    /// Üye girişi için e-postaya gönderilen tek kullanımlık 6 haneli kod.
    /// Kodun kendisi saklanmaz; yalnız özeti (hash) tutulur. 10 dakika geçerli, en fazla 5 deneme.
    /// </summary>
    public class LoginCode : BaseEntity
    {
        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        /// <summary>Kod ekranını bu isteğe bağlayan rastgele anahtar (tarayıcıda tutulur).</summary>
        public string Token { get; set; } = string.Empty;
        public string CodeHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int FailedAttempts { get; set; }
        public DateTime? UsedAt { get; set; }
        public string? RequestIp { get; set; }
    }
}
