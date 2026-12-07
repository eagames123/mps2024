using Microsoft.AspNetCore.Identity;
using Mps2024.Project.Business.Abstract;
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

        /// <summary>
        /// Canlı: hiç yönetici yoksa SeedAdmin:Email / SeedAdmin:Password ile ilk yöneticiyi oluşturur.
        /// Zaten bir yönetici varsa hiçbir şeye dokunmaz (ayar unutulsa bile şifre değişmez, yeni hesap açılmaz).
        /// İlk girişten sonra SeedAdmin:Password canlı ayar dosyasından silinmeli (CANLIYA-GECIS.md).
        /// </summary>
        public static async Task SeedFirstAdminIfNoneAsync(IServiceProvider services, IConfiguration configuration)
        {
            if (string.IsNullOrWhiteSpace(configuration["SeedAdmin:Email"]) || string.IsNullOrWhiteSpace(configuration["SeedAdmin:Password"]))
                return;

            using (var scope = services.CreateScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                if (await roleManager.RoleExistsAsync(AppRoles.Admin)
                    && (await userManager.GetUsersInRoleAsync(AppRoles.Admin)).Count > 0)
                {
                    scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder")
                        .LogWarning("SeedAdmin ayarı duruyor ama zaten yönetici var; hiçbir şey yapılmadı. Şifreyi canlı ayar dosyasından silin.");
                    return;
                }
            }

            await SeedDevelopmentAdminAsync(services, configuration);
        }

        /// <summary>
        /// Yalnız Development: deneme için sabit test yöneticisi ve test müşterisi.
        /// Bilgiler git'e girmeyen appsettings.Local.json'dan okunur (TestAdmin, TestCustomer).
        /// Test yöneticisinin şifresi her açılışta bu dosyadakine eşitlenir (sabit kalsın diye).
        /// </summary>
        public static async Task SeedDevelopmentTestAccountsAsync(IServiceProvider services, IConfiguration configuration)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            var email = configuration["TestAdmin:Email"];
            var password = configuration["TestAdmin:Password"];
            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
            {
                var user = await userManager.FindByEmailAsync(email);
                if (user == null)
                {
                    user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, Name = "Test", Surname = "Yönetici", Gender = "", ImageUrl = "" };
                    var r = await userManager.CreateAsync(user, password);
                    if (!r.Succeeded) { logger.LogError("Test yöneticisi oluşturulamadı: {Errors}", Join(r)); user = null; }
                }
                else if (!await userManager.CheckPasswordAsync(user, password))
                {
                    // Token sağlayıcı kayıtlı olmadığı için şifre kaldırılıp yeniden eklenir
                    await userManager.RemovePasswordAsync(user);
                    var r = await userManager.AddPasswordAsync(user, password);
                    if (!r.Succeeded) logger.LogError("Test yöneticisi şifresi eşitlenemedi: {Errors}", Join(r));
                }
                if (user != null)
                {
                    await userManager.SetLockoutEndDateAsync(user, null);
                    if (!await userManager.IsInRoleAsync(user, AppRoles.Admin)) await userManager.AddToRoleAsync(user, AppRoles.Admin);
                }
            }

            var phone = configuration["TestCustomer:Phone"];
            var customerEmail = configuration["TestCustomer:Email"];
            if (!string.IsNullOrWhiteSpace(phone) && !string.IsNullOrWhiteSpace(customerEmail))
            {
                var customers = scope.ServiceProvider.GetRequiredService<ICustomerService>();
                var normalized = Mps2024.Project.Business.PhoneNumber.Normalize(phone);
                var mevcut = await customers.GetAllAsync(onlyActive: false, search: normalized);
                if (mevcut.Count == 0)
                {
                    var sonuc = customers.Add(new Customer
                    {
                        FullName = configuration["TestCustomer:FullName"] ?? "Test Müşteri",
                        Phone = phone,
                        Email = customerEmail,
                        AdminNote = "Local test müşterisi (appsettings.Local.json)"
                    });
                    if (!sonuc.Success) logger.LogWarning("Test müşterisi eklenemedi: {Mesaj}", sonuc.Message);
                }
            }
        }

        private static string Join(IdentityResult result) =>
            string.Join(" | ", result.Errors.Select(e => e.Description));
    }
}
