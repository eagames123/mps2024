using Mps2024.Core.Entities;
using System.ComponentModel.DataAnnotations;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    public class ContactForm : BaseEntity
    {
        //public int id { get; set; }
        public string NameSurname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Message { get; set; }
        public string SendingMailAddress { get; set; }
        public string IpAddress { get; set; }
        public string CreateDate { get; set; }

        [Required]
        [StringLength(3)]
        public string CaptchaCode { get; set; }

        // KVKK (7 Ara 2026): ziyaretçi aydınlatma metnini okuduğunu işaretledi mi
        public bool KvkkAydinlatmaOkundu { get; set; }

    }
}
