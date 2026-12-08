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
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Yalnız local geliştirme: git'e girmeyen appsettings.Local.json (test hesabı şifresi vb.)
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);
}

// Görünüm dosyası değişince yeniden derleme yalnız geliştirmede (canlıda gereksiz yük)
var mvc = builder.Services.AddControllersWithViews();
if (builder.Environment.IsDevelopment()) mvc.AddRazorRuntimeCompilation();

// --- Canlı ortam ayarları (CANLIYA-GECIS.md) ---
// Site:HttpsZorunlu = true → http istekleri https'e yönlenir, HSTS ve tüm çerezler yalnız https.
//   SSL sertifikası kurulmadan AÇILMAMALI (site açılmaz).
// Site:AnaAdreseYonlendir = true → Site:Url dışındaki adresler (örn. www'siz) Site:Url'ye 301 ile yönlenir.
var httpsZorunlu = !builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Site:HttpsZorunlu");
var anaAdreseYonlendir = !builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Site:AnaAdreseYonlendir");
var siteUrl = builder.Configuration["Site:Url"];

if (httpsZorunlu)
{
    builder.Services.AddHsts(o => { o.MaxAge = TimeSpan.FromDays(180); });
    builder.Services.Configure<CookiePolicyOptions>(o => o.Secure = CookieSecurePolicy.Always);
}

// Giriş çerezlerini şifreleyen anahtarlar: canlıda diske (App_Data/anahtarlar) yazılır.
// Yazılmazsa site her yeniden başladığında (hosting bunu sık yapar) herkesin oturumu düşer.
if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddDataProtection()
        .SetApplicationName("MarvelPilatesStudio")
        .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "anahtarlar")));
}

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
builder.Services.AddScoped<ILessonPlanService, LessonPlanManager>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Mps2024.Project.WEB.UI.Services.PanelYetki>();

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
builder.Services.AddScoped<ISmsGonderici, SmsKapali>(); // SMS sağlayıcı seçilince değişecek (Services/Bildirim/SmsGonderici.cs)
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
    // Site:HttpsZorunlu açıksa yalnız https (yukarıdaki CookiePolicy de tüm çerezlere uygular)
    options.Cookie.SecurePolicy = httpsZorunlu ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    options.LoginPath = new PathString("/giris-yap");
    options.LogoutPath = new PathString("/cikis-yap");
    options.AccessDeniedPath = new PathString("/yetki-kontrol");
    // "Beni hatırla" işaretlenirse oturum en fazla 14 gün açık kalır
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// İlk yönetici hesabı: Development'ta User Secrets'tan (her açılışta kontrol)
if (app.Environment.IsDevelopment())
{
    await IdentitySeeder.SeedDevelopmentAdminAsync(app.Services, app.Configuration);
    await IdentitySeeder.SeedDevelopmentTestAccountsAsync(app.Services, app.Configuration);
}
else
{
    // Veritabanı:OtomatikGuncelle = true ise eksik migration'lar açılışta uygulanır (CANLIYA-GECIS.md)
    if (app.Configuration.GetValue<bool>("Veritabani:OtomatikGuncelle"))
    {
        using var scope = app.Services.CreateScope();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Veritabani");
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<DemoContext>();
            var bekleyen = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (bekleyen.Count > 0)
            {
                log.LogWarning("Veritabanı güncelleniyor: {Liste}", string.Join(", ", bekleyen));
                await db.Database.MigrateAsync();
            }
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Veritabanı otomatik güncellenemedi; SQL betiği elle çalıştırılmalı.");
        }
    }

    // Canlıda ilk yönetici: hiç yönetici yoksa SeedAdmin ayarından oluşturulur
    await IdentitySeeder.SeedFirstAdminIfNoneAsync(app.Services, app.Configuration);
}

if (!app.Environment.IsDevelopment())
{
    // Canlıda hata ayrıntısı gösterilmez, Türkçe hata sayfası açılır (HomeController.Error)
    app.UseExceptionHandler("/hata");
}

if (httpsZorunlu)
{
    app.UseHsts();
    app.UseHttpsRedirection();
    app.UseCookiePolicy();
}

// Ana adrese yönlendirme (örn. marvelpilatesstudio.com → www.marvelpilatesstudio.com)
if (anaAdreseYonlendir && Uri.TryCreate(siteUrl, UriKind.Absolute, out var anaAdres))
{
    app.Use(async (ctx, next) =>
    {
        var host = ctx.Request.Host.Host;
        // /saglik her adresten açılır (uptime servisi, hosting kontrolü)
        if (!string.Equals(host, anaAdres.Host, StringComparison.OrdinalIgnoreCase)
            && !ctx.Request.Path.StartsWithSegments("/saglik"))
        {
            var hedef = $"{anaAdres.Scheme}://{anaAdres.Authority}{ctx.Request.PathBase}{ctx.Request.Path}{ctx.Request.QueryString}";
            ctx.Response.Redirect(hedef, permanent: true);
            return;
        }
        await next();
    });
}

// 404, 403, 429 gibi durumlarda boş sayfa yerine hata sayfası
app.UseStatusCodePagesWithReExecute("/hata/{0}");

// Uptime servisi / hosting için: site ayakta mı? (veritabanına dokunmaz, siteyi uyanık tutar)
app.MapGet("/saglik", () => Results.Text("ok", "text/plain"));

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
