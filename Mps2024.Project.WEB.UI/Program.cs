using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Concrete;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.DataAccess.Concrete;
using Mps2024.Project.DataAccess.Concrete.EntityFramework;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;
using Mps2024.Project.WEB.UI.Models;
using Mps2024.Project.WEB.UI.Services;
using Mps2024.Project.WEB.UI.Services.Bildirim;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Yalnız local geliştirme: git'e girmeyen appsettings.Local.json (test hesabı şifresi vb.)
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);
}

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

// Pilates tabloları (6. adım): müşteri, eğitmen, paket, ders, rezervasyon, ayarlar
builder.Services.AddScoped<ICustomerDal, EfCustomerDal>();
builder.Services.AddScoped<IInstructorDal, EfInstructorDal>();
builder.Services.AddScoped<IPackageDefinitionDal, EfPackageDefinitionDal>();
builder.Services.AddScoped<ICustomerPackageDal, EfCustomerPackageDal>();
builder.Services.AddScoped<IClassSessionDal, EfClassSessionDal>();
builder.Services.AddScoped<IReservationDal, EfReservationDal>();
builder.Services.AddScoped<IStudioSettingDal, EfStudioSettingDal>();
builder.Services.AddScoped<IStudioSettingService, StudioSettingManager>();
builder.Services.AddScoped<ICustomerService, CustomerManager>();
builder.Services.AddScoped<IInstructorService, InstructorManager>();
builder.Services.AddScoped<IPackageService, PackageManager>();
builder.Services.AddScoped<IClassSessionService, ClassSessionManager>();
builder.Services.AddScoped<IReservationService, ReservationManager>();

// İçerik yönetimi + blog (6e. adım)
builder.Services.AddScoped<ISiteContentDal, EfSiteContentDal>();
builder.Services.AddScoped<IGalleryImageDal, EfGalleryImageDal>();
builder.Services.AddScoped<IBlogCategoryDal, EfBlogCategoryDal>();
builder.Services.AddScoped<IBlogPostDal, EfBlogPostDal>();
builder.Services.AddScoped<ISiteContentService, SiteContentManager>();
builder.Services.AddScoped<IGalleryService, GalleryManager>();
builder.Services.AddScoped<IBlogService, BlogManager>();
builder.Services.AddScoped<GorselYukleyici>();

// Üye girişi (şifresiz, e-postaya kod)
builder.Services.AddScoped<ILoginCodeDal, EfLoginCodeDal>();
builder.Services.AddScoped<ICustomerLoginService, CustomerLoginManager>();
builder.Services.AddScoped<LoginCodeMailSender>();

// E-posta (SMTP) ayarları: appsettings.json "Smtp" bölümü; şifre User Secrets / Production ayarında
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection(SmtpSettings.SectionName));
builder.Services.AddScoped<ContactMailSender>();

// Bildirimler (7. adım): e-posta + telefon (Web Push). Anahtarlar: "WebPush" bölümü (gizli anahtar User Secrets / Production)
builder.Services.Configure<WebPushAyarlari>(builder.Configuration.GetSection(WebPushAyarlari.SectionName));
builder.Services.AddScoped<IPushSubscriptionDal, EfPushSubscriptionDal>();
builder.Services.AddScoped<INotificationLogDal, EfNotificationLogDal>();
builder.Services.AddScoped<INotificationService, NotificationManager>();
builder.Services.AddScoped<Bildirimci>();
builder.Services.AddSingleton<BildirimKuyrugu>();
builder.Services.AddHostedService<BildirimGonderici>();
builder.Services.AddSingleton<BildirimZamanlayici>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<BildirimZamanlayici>());

// İletişim formu spam koruması: aynı IP'den 10 dakikada en fazla 5 gönderim
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimitPolicies.MemberLogin, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0
            }));
    options.AddPolicy(RateLimitPolicies.ContactForm, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0
            }));
});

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
    await IdentitySeeder.SeedDevelopmentTestAccountsAsync(app.Services, app.Configuration);
}

if (!app.Environment.IsDevelopment())
{
    // Canlıda hata ayrıntısı gösterilmez, Türkçe hata sayfası açılır (HomeController.Error)
    app.UseExceptionHandler("/hata");
}

// 404, 403, 429 gibi durumlarda boş sayfa yerine hata sayfası
app.UseStatusCodePagesWithReExecute("/hata/{0}");

app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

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
