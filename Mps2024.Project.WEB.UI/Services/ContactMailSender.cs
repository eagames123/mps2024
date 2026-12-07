using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Models;

namespace Mps2024.Project.WEB.UI.Services
{
    /// <summary>
    /// İletişim formu bildirimini stüdyoya e-posta ile gönderir.
    /// E-posta ziyaretçiye değil stüdyo adreslerine gider; ziyaretçi "Yanıtla" adresi olur.
    /// (Ziyaretçinin yazdığı adrese mail atmak, siteyi spam aracına çevirebilirdi.)
    /// </summary>
    public class ContactMailSender
    {
        private readonly SmtpSettings _settings;
        private readonly ILogger<ContactMailSender> _logger;

        public ContactMailSender(IOptions<SmtpSettings> settings, ILogger<ContactMailSender> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        /// <returns>Gönderildiyse true. SMTP ayarı yoksa ya da hata olursa false (hata loglanır).</returns>
        public async Task<bool> SendContactNotificationAsync(ContactForm form)
        {
            if (!_settings.IsConfigured)
            {
                _logger.LogWarning("SMTP ayarları eksik (Smtp bölümü / Smtp:Password); iletişim formu e-postası gönderilmedi. Kayıt veritabanında.");
                return false;
            }

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(_settings.FromAddress, _settings.FromName),
                    Subject = $"İletişim Formu - {form.NameSurname}",
                    IsBodyHtml = false,
                    Body =
                        $"Ad Soyad : {form.NameSurname}\n" +
                        $"E-posta  : {form.Email}\n" +
                        $"Telefon  : {form.Phone}\n" +
                        $"Tarih    : {form.CreateDate}\n" +
                        $"IP       : {form.IpAddress}\n\n" +
                        $"Mesaj:\n{form.Message}"
                };

                foreach (var address in _settings.NotifyTo.Where(a => !string.IsNullOrWhiteSpace(a)))
                {
                    message.To.Add(address);
                }
                message.ReplyToList.Add(new MailAddress(form.Email, form.NameSurname));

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
                _logger.LogError(ex, "İletişim formu e-postası gönderilemedi (kayıt id: {Id}).", form.id);
                return false;
            }
        }
    }
}
