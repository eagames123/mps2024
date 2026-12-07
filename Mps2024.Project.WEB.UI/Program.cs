using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Concrete;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.DataAccess.Concrete;
using Mps2024.Project.DataAccess.Concrete.EntityFramework;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

// Bağlantı bilgisi koda yazılmaz. Local: appsettings.Development.json,
// canlı: appsettings.Production.json (repoya girmez) ya da ortam değişkeni.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection ayarı bulunamadı.");

builder.Services.AddDbContext<DemoContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    // Şifre: en az 8 karakter + büyük harf, küçük harf, rakam, sembol (Identity varsayılanı)
    options.Password.RequiredLength = 8;

    // Kaba kuvvet denemelerine karşı: 5 hatalı denemede 15 dk kilit
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<DemoContext>();

builder.Services.AddScoped<IContactFormService, ContactFormManager>();
builder.Services.AddScoped<IContactFormDal, EfContactFormDal>();

builder.Services.AddSession(option =>
{
    // Oturum süresi 10 dk
    option.IdleTimeout = TimeSpan.FromMinutes(10);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    // Varsayılan çerez ayarları korunur (HttpOnly vb.), sadece gerekenler değiştirilir.
    // Not: Daha önce "new CookieBuilder()" atanıyordu; bu HttpOnly'yi kapatıyordu.
    options.Cookie.Name = "MPSPanelCookie";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // Canlıda SSL kurulunca Always yapılacak (bkz. PROJE-NOTLARI, adım 8)
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.LoginPath = new PathString("/giris-yap");
    options.LogoutPath = new PathString("/cikis-yap");
    options.AccessDeniedPath = new PathString("/yetki-kontrol");
    // "Beni hatırla" işaretlenirse oturum en fazla 14 gün açık kalır
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// İlk yönetici hesabı: yalnızca Development'ta, bilgiler User Secrets'tan
if (app.Environment.IsDevelopment())
{
    await IdentitySeeder.SeedDevelopmentAdminAsync(app.Services, app.Configuration);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Default}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
