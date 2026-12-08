using System.Threading.Channels;

namespace Mps2024.Project.WEB.UI.Services.Bildirim
{
    /// <summary>Telefon (Web Push) anahtarları. Gizli anahtar repoda değil: local User Secrets, canlıda appsettings.Production.json.</summary>
    public class WebPushAyarlari
    {
        public const string SectionName = "WebPush";
        public string PublicKey { get; set; } = string.Empty;
        public string PrivateKey { get; set; } = string.Empty;
        /// <summary>Push servislerinin sorun olursa ulaşacağı adres (mailto: ya da https:).</summary>
        public string Subject { get; set; } = "mailto:info@marvelpilatesstudio.com";

        public bool IsConfigured => !string.IsNullOrWhiteSpace(PublicKey) && !string.IsNullOrWhiteSpace(PrivateKey);
    }

    /// <param name="Baslik">Bildirim başlığı / e-posta konusu.</param>
    /// <param name="Metin">Kısa metin (push) ve e-postanın gövdesi.</param>
    /// <param name="Adres">Bildirime dokununca açılacak site içi adres (/hesabim gibi).</param>
    /// <param name="Etiket">Aynı etiketli push bildirimi telefonda öncekinin yerine geçer.</param>
    public record BildirimMesaji(string Baslik, string Metin, string Adres, string Etiket);

    public record EpostaAlici(string Adres, string Ad);

    /// <summary>Tek bir gönderim işi: hangi hesapların telefonlarına, hangi e-postalara, (SMS açıksa) hangi numaralara.</summary>
    public record BildirimIsi(BildirimMesaji Mesaj, IReadOnlyList<int> PushHesaplari, IReadOnlyList<EpostaAlici> Epostalar,
        IReadOnlyList<string>? SmsNumaralari = null);

    /// <summary>
    /// İstek sırasında oluşan bildirimler buraya eklenir, BildirimGonderici arka planda gönderir
    /// (SMTP / push yavaşsa sayfa beklemez). Site kapanırsa kuyrukta kalanlar gider (kalıcı değil).
    /// </summary>
    public class BildirimKuyrugu
    {
        private readonly Channel<BildirimIsi> _kanal = Channel.CreateBounded<BildirimIsi>(
            new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });

        public void Ekle(BildirimIsi is_)
        {
            if (is_.PushHesaplari.Count == 0 && is_.Epostalar.Count == 0 && (is_.SmsNumaralari?.Count ?? 0) == 0) return;
            _kanal.Writer.TryWrite(is_);
        }

        public IAsyncEnumerable<BildirimIsi> OkuAsync(CancellationToken ct) => _kanal.Reader.ReadAllAsync(ct);
    }
}
