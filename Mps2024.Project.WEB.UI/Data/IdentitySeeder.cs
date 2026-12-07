using Microsoft.AspNetCore.Identity;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.WEB.UI.Data
{
    /// <summary>
    /// Yalnızca Development ortamında ilk yönetici hesabını oluşturur.
    /// E-posta ve şifre koda yazılmaz; User Secrets'tan (SeedAdmin bölümü) okunur.
    /// </summary>
    public static class IdentitySeeder
    {
        public static async Task SeedDevelopmentAdminAsync(IServiceProvider services, IConfiguration configuration)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            // 1) Admin rolü yoksa oluştur
            if (!await roleManager.RoleExistsAsync(AppRoles.Admin))
            {
                var roleResult = await roleManager.CreateAsync(new AppRole { Name = AppRoles.Admin });
                if (!roleResult.Succeeded)
                {
                    logger.LogError("Admin rolü oluşturulamadı: {Errors}", Join(roleResult));
                    return;
                }
            }

            // 2) Ayarları oku (User Secrets)
            var email = configuration["SeedAdmin:Email"];
            var password = configuration["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("SeedAdmin:Email / SeedAdmin:Password ayarı yok, ilk yönetici oluşturulmadı. " +
                                  "WEB.UI klasöründe 'dotnet user-secrets set' ile ekleyin.");
                return;
            }

            // 3) Kullanıcı yoksa oluştur (varsa şifresine dokunulmaz)
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    Name = configuration["SeedAdmin:Name"] ?? "Yönetici",
                    Surname = configuration["SeedAdmin:Surname"] ?? "",
                    Gender = "",
                    ImageUrl = ""
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    logger.LogError("İlk yönetici oluşturulamadı: {Errors}", Join(createResult));
                    return;
                }
                logger.LogInformation("İlk yönetici oluşturuldu: {Email}", email);
            }

            // 4) Admin rolünde değilse role ekle
            if (!await userManager.IsInRoleAsync(user, AppRoles.Admin))
            {
                var addResult = await userManager.AddToRoleAsync(user, AppRoles.Admin);
                if (!addResult.Succeeded)
                {
                    logger.LogError("Kullanıcı Admin rolüne eklenemedi: {Errors}", Join(addResult));
                }
            }
        }

        private static string Join(IdentityResult result) =>
            string.Join(" | ", result.Errors.Select(e => e.Description));
    }
}
