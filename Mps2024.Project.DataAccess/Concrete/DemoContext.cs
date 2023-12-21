using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete
{
    public class DemoContext : IdentityDbContext<AppUser, AppRole, int>
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Data Source=104.247.162.242\\MSSQLSERVER2019; Initial Catalog=erkansa1_mps;User ID=erkansa1_admin;Password=@vz7Nx7vioP%9Kaj;Integrated Security=False;TrustServerCertificate=True;");

        }
        public DbSet<ContactForm> ContactForm { get; set; }

    }
}
