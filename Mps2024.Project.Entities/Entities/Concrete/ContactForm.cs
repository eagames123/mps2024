using Mps2024.Core.Entities;
using System.ComponentModel.DataAnnotations;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    public class ContactForm : BaseEntity
    {
        public string NameSurname { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string SendingMailAddress { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string CreateDate { get; set; } = string.Empty;

        [Required]
        [StringLength(3)]
        public string CaptchaCode { get; set; } = string.Empty;

        // KVKK (7 Ara 2026): ziyaretçi aydınlatma metnini okuduğunu işaretledi mi
        public bool KvkkAydinlatmaOkundu { get; set; }

    }
}
