namespace Mps2024.Project.WEB.UI.Services
{
    /// <summary>Program.cs'te tanımlanan istek sınırlama (rate limit) kurallarının adları.</summary>
    public static class RateLimitPolicies
    {
        /// <summary>İletişim formu: aynı IP'den 10 dakikada en fazla 5 gönderim.</summary>
        public const string ContactForm = "contact-form";
    }
}
