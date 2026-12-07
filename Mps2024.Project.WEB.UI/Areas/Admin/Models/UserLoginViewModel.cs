using System.ComponentModel.DataAnnotations;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Models
{
    public class UserLoginViewModel
    {
        [Required(ErrorMessage = "Lütfen e-posta adresinizi giriniz")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen şifrenizi giriniz")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
