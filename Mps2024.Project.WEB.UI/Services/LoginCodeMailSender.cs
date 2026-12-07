using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Mps2024.Project.WEB.UI.Models;

namespace Mps2024.Project.WEB.UI.Services
{
    /// <summary>Üye girişi kodunu müşterinin e-postasına gönderir (iletişim formuyla aynı SMTP ayarları).</summary>
    public class LoginCodeMailSender
    {
        private readonly SmtpSettings _settings;
        private readonly ILogger<LoginCodeMailSender> _logger;

        public LoginCodeMailSender(IOptions<SmtpSettings> settings, ILogger<LoginCodeMailSender> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_settings.Host) &&
            !string.IsNullOrWhiteSpace(_settings.Password) &&
            !string.IsNullOrWhiteSpace(_settings.FromAddress);

        /// <returns>Gönderildiyse true; SMTP ayarı yoksa ya da hata olursa false (kod loglanmaz).</returns>
        public async Task<bool> SendLoginCodeAsync(string toAddress, string fullName, string code)
        {
            if (!IsConfigured)
            {
                _logger.LogWarning("SMTP ayarları eksik; üye girişi kodu e-postası gönderilmedi.");
                return false;
            }

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(_settings.FromAddress, _settings.FromName),
                    Subject = $"Giriş kodunuz: {code}",
                    IsBodyHtml = false,
                    Body =
                        $"Merhaba {fullName},\n\n" +
                        $"Marvel Pilates Studio üye girişi kodunuz: {code}\n\n" +
                        "Kod 10 dakika geçerlidir ve yalnızca bir kez kullanılabilir.\n" +
                        "Bu isteği siz yapmadıysanız bu e-postayı dikkate almayın.\n\n" +
                        "Marvel Pilates Studio"
                };
                message.To.Add(new MailAddress(toAddress, fullName));

                using var client = new SmtpClient(_settings.Host, _settings.Port)
                {
                    EnableSsl = _settings.EnableSsl,
                    Credentials = new NetworkCredential(
                        string.IsNullOrWhiteSpace(_settings.UserName) ? _settings.FromAddress : _settings.UserName,
                        _settings.Password)
                };

                await client.SendMailAsync(message);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Üye girişi kodu e-postası gönderilemedi.");
                return false;
            }
        }
    }
}
