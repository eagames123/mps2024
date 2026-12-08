using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.WEB.UI.Models;
using WebPush;
using PushAboneligi = WebPush.PushSubscription;

namespace Mps2024.Project.WEB.UI.Services.Bildirim
{
    /// <summary>
    /// Kuyruktaki bildirimleri gönderir: telefona Web Push, e-postaya SMTP.
    /// SMTP ya da push ayarı yoksa o kanal atlanır (local'de SMTP şifresi yoksa e-posta gitmez, loga yazılır).
    /// </summary>
    public class BildirimGonderici : BackgroundService
    {
        private readonly BildirimKuyrugu _kuyruk;
        private readonly IServiceScopeFactory _scopes;
        private readonly SmtpSettings _smtp;
        private readonly WebPushAyarlari _push;
        private readonly ILogger<BildirimGonderici> _log;
        private readonly WebPushClient _pushClient = new();
        /// <summary>E-postadaki bağlantılar için site adresi (ayar: Site:Url).</summary>
        private readonly string _siteUrl;

        public BildirimGonderici(BildirimKuyrugu kuyruk, IServiceScopeFactory scopes, IOptions<SmtpSettings> smtp,
            IOptions<WebPushAyarlari> push, IConfiguration config, ILogger<BildirimGonderici> log)
        {
            _siteUrl = (config["Site:Url"] ?? "https://www.marvelpilatesstudio.com").TrimEnd('/');
            _kuyruk = kuyruk;
            _scopes = scopes;
            _smtp = smtp.Value;
            _push = push.Value;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_push.IsConfigured) _log.LogWarning("WebPush anahtarları yok; telefon bildirimleri gönderilmeyecek.");
            if (!_smtp.IsConfigured) _log.LogWarning("SMTP ayarları eksik; bildirim e-postaları gönderilmeyecek.");

            try
            {
                await foreach (var is_ in _kuyruk.OkuAsync(stoppingToken))
                {
                    try
                    {
                        await PushGonderAsync(is_);
                        await EpostaGonderAsync(is_);
                        await SmsGonderAsync(is_);
                    }
                    catch (Exception ex)
                    {
                        _log.LogError(ex, "Bildirim gönderilemedi: {Baslik}", is_.Mesaj.Baslik);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // site kapanıyor
            }
        }

        private async Task SmsGonderAsync(BildirimIsi is_)
        {
            if (is_.SmsNumaralari == null || is_.SmsNumaralari.Count == 0) return;
            using var scope = _scopes.CreateScope();
            var sms = scope.ServiceProvider.GetRequiredService<ISmsGonderici>();
            if (!sms.Acik) return;
            foreach (var numara in is_.SmsNumaralari.Distinct())
            {
                try
                {
                    await sms.GonderAsync(numara, is_.Mesaj.Metin);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "SMS gönderilemedi: {Baslik}", is_.Mesaj.Baslik);
                }
            }
        }

        private async Task PushGonderAsync(BildirimIsi is_)
        {
            if (!_push.IsConfigured || is_.PushHesaplari.Count == 0) return;

            using var scope = _scopes.CreateScope();
            var servis = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var abonelikler = servis.GetSubscriptions(is_.PushHesaplari);
            if (abonelikler.Count == 0) return;

            var vapid = new VapidDetails(_push.Subject, _push.PublicKey, _push.PrivateKey);
            var govde = JsonSerializer.Serialize(new
            {
                title = is_.Mesaj.Baslik,
                body = is_.Mesaj.Metin,
                url = is_.Mesaj.Adres,
                tag = is_.Mesaj.Etiket
            });

            foreach (var a in abonelikler)
            {
                try
                {
                    await _pushClient.SendNotificationAsync(new PushAboneligi(a.Endpoint, a.P256dh, a.Auth), govde, vapid);
                }
                catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
                {
                    // Kullanıcı izni kaldırmış ya da uygulamayı silmiş: abonelik artık geçersiz
                    servis.RemoveEndpoint(a.Endpoint);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Push bildirimi gönderilemedi (abonelik {Id}).", a.id);
                }
            }
        }

        private async Task EpostaGonderAsync(BildirimIsi is_)
        {
            if (is_.Epostalar.Count == 0) return;
            if (!_smtp.IsConfigured)
            {
                _log.LogInformation("SMTP ayarı yok; e-posta gönderilmedi: \"{Baslik}\" ({Adet} alıcı): {Metin}", is_.Mesaj.Baslik, is_.Epostalar.Count, is_.Mesaj.Metin);
                return;
            }

            using var client = new SmtpClient(_smtp.Host, _smtp.Port)
            {
                EnableSsl = _smtp.EnableSsl,
                Credentials = new NetworkCredential(
                    string.IsNullOrWhiteSpace(_smtp.UserName) ? _smtp.FromAddress : _smtp.UserName, _smtp.Password)
            };

            foreach (var alici in is_.Epostalar)
            {
                try
                {
                    using var mesaj = new MailMessage
                    {
                        From = new MailAddress(_smtp.FromAddress, _smtp.FromName),
                        Subject = is_.Mesaj.Baslik,
                        IsBodyHtml = false,
                        Body = $"Merhaba {alici.Ad},\n\n{is_.Mesaj.Metin}\n\n" +
                               (string.IsNullOrEmpty(is_.Mesaj.Adres) ? "" : $"Ayrıntılar: {_siteUrl}{is_.Mesaj.Adres}\n\n") +
                               "Marvel Pilates Studio\n\n" +
                               "Bu e-postaları almak istemiyorsanız sitedeki Hesabım sayfasından kapatabilirsiniz."
                    };
                    mesaj.To.Add(new MailAddress(alici.Adres, alici.Ad));
                    await client.SendMailAsync(mesaj);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Bildirim e-postası gönderilemedi: \"{Baslik}\".", is_.Mesaj.Baslik);
                }
            }
        }
    }
}
