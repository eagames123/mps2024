using System.ComponentModel.DataAnnotations;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.WEB.UI.Models
{
    public class MemberLoginModel
    {
        [Required(ErrorMessage = "Telefon numaranızı veya e-posta adresinizi yazın.")]
        [StringLength(150)]
        [Display(Name = "Telefon veya e-posta")]
        public string Identifier { get; set; } = string.Empty;
    }

    public class MemberCodeModel
    {
        [Required]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-postanıza gelen 6 haneli kodu yazın.")]
        [StringLength(10)]
        [Display(Name = "Kod")]
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>Müşteri sayfası (/hesabim).</summary>
    public class MemberAccountViewModel
    {
        public Customer Customer { get; init; } = null!;
        public List<CustomerPackageSummary> Packages { get; init; } = new();
        public List<Reservation> Upcoming { get; init; } = new();
        public List<Reservation> Past { get; init; } = new();
        /// <summary>Kayıt olunabilecek boş dersler (geçerli paketine uyanlar).</summary>
        public List<ClassSessionSummary> Available { get; init; } = new();
        public bool CanBook { get; init; }
        public bool CanCancel { get; init; }
    }
}
