namespace Mps2024.Project.WEB.UI.Services.Bildirim
{
    /// <summary>
    /// SMS gönderimi. Şimdilik KAPALI (ücretli servis; sağlayıcı seçimi kullanıcıda).
    /// Bir SMS firması (Netgsm, İleti Merkezi, Verimor vb.) seçilince bu arayüzün o firmaya göre bir uygulaması yazılır,
    /// Program.cs'te SmsKapali yerine kaydedilir ve appsettings'e "Sms" bölümü (kullanıcı adı/şifre/başlık) eklenir.
    /// Hangi bildirimlerin SMS'e de gideceği Bildirimci'de (hatırlatmalar ve paket yenileme uyarıları).
    /// </summary>
    public interface ISmsGonderici
    {
        bool Acik { get; }
        /// <param name="telefon">Tek biçimde saklanan numara (05551234567).</param>
        Task GonderAsync(string telefon, string metin);
    }

    /// <summary>SMS servisi yokken: hiçbir şey göndermez, yalnız loga yazar (Development'ta metni görmek için).</summary>
    public class SmsKapali : ISmsGonderici
    {
        private readonly ILogger<SmsKapali> _log;
        public SmsKapali(ILogger<SmsKapali> log) => _log = log;
        public bool Acik => false;
        public Task GonderAsync(string telefon, string metin)
        {
            _log.LogInformation("SMS kapalı; gönderilmedi: {Metin}", metin);
            return Task.CompletedTask;
        }
    }
}
