using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    /// <summary>Şifresiz üye girişi: telefon veya e-posta → e-postaya 6 haneli kod → giriş.</summary>
    public interface ICustomerLoginService
    {
        /// <summary>
        /// Kod ister. Müşteri bulunamasa da bir Token döner (kimin kayıtlı olduğu dışarıdan anlaşılmasın diye).
        /// Customer ve Code yalnız gerçekten yeni kod üretildiğinde doludur; e-postayı çağıran gönderir.
        /// </summary>
        LoginCodeRequest RequestCode(string identifier, string? ip);

        /// <summary>Kodu doğrular. Başarılıysa müşteriyi döner; değilse Error dolu.</summary>
        LoginCodeVerification VerifyCode(string token, string code);
    }

    public class LoginCodeRequest
    {
        public string Token { get; init; } = string.Empty;
        public Customer? Customer { get; init; }
        public string? Code { get; init; }
    }

    public class LoginCodeVerification
    {
        public Customer? Customer { get; init; }
        public string? Error { get; init; }
        public bool Success => Customer != null;
    }
}
