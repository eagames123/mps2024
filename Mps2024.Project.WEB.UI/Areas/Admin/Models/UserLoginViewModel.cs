using System.ComponentModel.DataAnnotations;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Models
{
    public class UserLoginViewModel
    {
        [Required(ErrorMessage = "Lütfen e-posta adresinizi giriniz")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Lütfen şifrenizi giriniz")]
        public string Password { get; set; }
    }
}
