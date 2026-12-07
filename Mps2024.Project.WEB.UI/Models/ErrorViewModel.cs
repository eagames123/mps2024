namespace Mps2024.Project.WEB.UI.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public int StatusCode { get; set; } = 500;

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        public string Title => StatusCode switch
        {
            404 => "Sayfa bulunamadı",
            403 => "Bu sayfaya erişim izniniz yok",
            429 => "Çok fazla deneme yapıldı",
            _ => "Bir hata oluştu"
        };

        public string Description => StatusCode switch
        {
            404 => "Aradığınız sayfa taşınmış ya da kaldırılmış olabilir.",
            403 => "Bu sayfayı görüntülemek için yetkiniz bulunmuyor.",
            429 => "Kısa sürede çok fazla istek gönderdiniz. Lütfen birkaç dakika sonra tekrar deneyin.",
            _ => "İsteğiniz işlenirken beklenmeyen bir sorun oluştu. Lütfen daha sonra tekrar deneyin."
        };
    }
}
