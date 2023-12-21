using Microsoft.AspNetCore.Identity;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    public class AppUser : IdentityUser<int>
    {

        public string ImageUrl { get; set; }

        public string Name { get; set; }

        public string Surname { get; set; }

        public string Gender { get; set; }

    }
}
