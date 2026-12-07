namespace Mps2024.Project.WEB.UI.Models
{
    /// <summary>
    /// appsettings.json içindeki "Smtp" bölümü. Şifre burada tutulmaz:
    /// local'de User Secrets (Smtp:Password), canlıda appsettings.Production.json.
    /// </summary>
    public class SmtpSettings
    {
        public const string SectionName = "Smtp";

        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string FromName { get; set; } = "Marvel Pilates Studio";

        /// <summary>İletişim formu bildiriminin gideceği adresler.</summary>
        public List<string> NotifyTo { get; set; } = new();

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Host) &&
            !string.IsNullOrWhiteSpace(Password) &&
            !string.IsNullOrWhiteSpace(FromAddress) &&
            NotifyTo.Count > 0;
    }
}
