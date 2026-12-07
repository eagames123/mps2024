using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete
{
    public class DemoContext : IdentityDbContext<AppUser, AppRole, int>
    {
        // Bağlantı bilgisi burada tutulmaz; Program.cs içinde yapılandırmadan verilir.
        public DemoContext(DbContextOptions<DemoContext> options) : base(options)
        {
        }

        public DbSet<ContactForm> ContactForm { get; set; }
    }
}
