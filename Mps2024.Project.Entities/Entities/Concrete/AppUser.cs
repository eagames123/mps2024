using Microsoft.AspNetCore.Identity;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    public class AppUser : IdentityUser<int>
    {
        public string ImageUrl { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Surname { get; set; } = string.Empty;

        public string Gender { get; set; } = string.Empty;
    }
}
