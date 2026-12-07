using System.ComponentModel.DataAnnotations;

namespace Mps2024.Project.WEB.UI.Models
{
    /// <summary>
    /// İletişim formundan gelen veri. Veritabanı nesnesi (ContactForm) doğrudan formdan
    /// doldurulmaz; böylece IP, tarih gibi alanlar dışarıdan değiştirilemez.
    /// </summary>
    public class ContactFormViewModel
    {
        [Required(ErrorMessage = "Lütfen adınızı ve soyadınızı yazın.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string NameSurname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen e-posta adresinizi yazın.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
        [StringLength(150)]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen telefon numaranızı yazın.")]
        [RegularExpression(@"^[0-9+\s()\-]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası yazın.")]
        [Display(Name = "Telefon")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen mesajınızı yazın.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Mesaj 10 ile 2000 karakter arasında olmalı.")]
        [Display(Name = "Mesaj")]
        public string Message { get; set; } = string.Empty;

        /// <summary>KVKK: ziyaretçi aydınlatma metnini okuduğunu işaretlemeli (rıza değil, bilgilendirme onayı).</summary>
        [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için KVKK Aydınlatma Metni'ni okuduğunuzu işaretleyin.")]
        [Display(Name = "Aydınlatma metni")]
        public bool AydinlatmaOkundu { get; set; }

        [Required(ErrorMessage = "Lütfen toplama işleminin sonucunu yazın.")]
        [StringLength(3, ErrorMessage = "Toplama sonucunu kontrol edin.")]
        [Display(Name = "Sonuç")]
        public string CaptchaCode { get; set; } = string.Empty;
    }
}
