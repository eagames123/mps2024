using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using Mps2024.Project.WEB.UI.Data;
using Mps2024.Project.WEB.UI.Models;
using Mps2024.Project.WEB.UI.Services;
using Mps2024.Project.WEB.UI.Services.Bildirim;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>
    /// Üye (müşteri) girişi ve müşteri sayfası. Şifre yok: telefon veya e-posta yazılır,
    /// e-postaya 6 haneli kod gelir. (İleride SMS paketi alınırsa kod SMS ile de gönderilebilir.)
    /// </summary>
    public class AccountController : Controller
    {
        private const string TokenKey = "uyeGirisToken";

        private readonly ICustomerLoginService _login;
        private readonly ICustomerService _customers;
        private readonly IPackageService _packages;
        private readonly IReservationService _reservations;
        private readonly IClassSessionService _sessions;
        private readonly IStudioSettingService _settings;
        private readonly UserManager<AppUser> _users;
        private readonly SignInManager<AppUser> _signIn;
        private readonly RoleManager<AppRole> _roles;
        private readonly LoginCodeMailSender _mail;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<AccountController> _logger;

        public AccountController(ICustomerLoginService login, ICustomerService customers, IPackageService packages,
            IReservationService reservations, IClassSessionService sessions, IStudioSettingService settings,
            UserManager<AppUser> users, SignInManager<AppUser> signIn, RoleManager<AppRole> roles,
            LoginCodeMailSender mail, IWebHostEnvironment env, ILogger<AccountController> logger)
        {
            _login = login;
            _customers = customers;
            _packages = packages;
            _reservations = reservations;
            _sessions = sessions;
            _settings = settings;
            _users = users;
            _signIn = signIn;
            _roles = roles;
            _mail = mail;
            _env = env;
            _logger = logger;
        }

        // ---------- Giriş ----------

        [HttpGet("uye-girisi")]
        public IActionResult Login()
        {
            if (User.IsInRole(AppRoles.Customer)) return RedirectToAction(nameof(Index));
            return View(new MemberLoginModel());
        }

        [HttpPost("uye-girisi")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.MemberLogin)]
        public async Task<IActionResult> Login(MemberLoginModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var istek = _login.RequestCode(model.Identifier, ip);
            if (istek.Customer != null && istek.Code != null)
            {
                var gonderildi = await _mail.SendLoginCodeAsync(istek.Customer.Email!, istek.Customer.FullName, istek.Code);
                // Yalnız geliştirme ortamında, e-posta ayarı yoksa kod ekranda gösterilir (canlıda asla)
                if (!gonderildi && _env.IsDevelopment()) TempData["gelistirmeKodu"] = istek.Code;
            }

            TempData[TokenKey] = istek.Token;
            return RedirectToAction(nameof(Code));
        }

        [HttpGet("uye-girisi/kod")]
        public IActionResult Code()
        {
            if (TempData.Peek(TokenKey) is not string token) return RedirectToAction(nameof(Login));
            ViewBag.GelistirmeKodu = TempData["gelistirmeKodu"] as string;
            return View(new MemberCodeModel { Token = token });
        }

        [HttpPost("uye-girisi/kod")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.MemberLogin)]
        public async Task<IActionResult> Code(MemberCodeModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var sonuc = _login.VerifyCode(model.Token, model.Code);
            if (!sonuc.Success)
            {
                ModelState.AddModelError(nameof(model.Code), sonuc.Error ?? "Kod doğrulanamadı.");
                model.Code = string.Empty;
                return View(model);
            }

            var user = await EnsureMemberUserAsync(sonuc.Customer!);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Giriş yapılamadı. Lütfen stüdyoyla iletişime geçin.");
                return View(model);
            }

            // Mevcut bir oturum (örn. yönetici) varsa kapatılıp üye olarak açılır; telefonda uzun süre açık kalır
            await _signIn.SignOutAsync();
            await _signIn.SignInAsync(user, isPersistent: true);
            TempData.Remove(TokenKey);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("uye-cikis")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // ---------- Müşteri sayfası ----------

        [HttpGet("hesabim")]
        public async Task<IActionResult> Index()
        {
            var c = await CurrentCustomerAsync();
            if (c == null) return RedirectToAction(nameof(Login));

            var now = StudioClock.Now;
            var paketler = _packages.GetCustomerPackages(c.id);
            var kayitlar = await _reservations.GetCustomerReservationsAsync(c.id);
            var gelecek = kayitlar
                .Where(r => r.Status == ReservationStatus.Reserved && r.ClassSession != null && !r.ClassSession.IsCancelled && r.ClassSession.StartTime > now)
                .OrderBy(r => r.ClassSession!.StartTime).ToList();
            var gecmis = kayitlar.Except(gelecek).OrderByDescending(r => r.ClassSession!.StartTime).Take(30).ToList();

            // Geçerli paketine uyan, boş yeri olan, kayıtlı olmadığı dersler (14 gün)
            var gecerli = paketler.Where(p => p.IsUsable).ToList();
            var herTur = gecerli.Any(p => p.Package.ClassType == null);
            var turler = gecerli.Where(p => p.Package.ClassType != null).Select(p => p.Package.ClassType!.Value).ToHashSet();
            var kayitliDersler = kayitlar.Where(r => r.Status != ReservationStatus.Cancelled).Select(r => r.ClassSessionId).ToHashSet();
            var bos = gecerli.Count == 0 ? new List<Business.Results.ClassSessionSummary>() :
                (await _sessions.GetSessionsAsync(now, now.Date.AddDays(15)))
                .Where(s => !s.Session.IsCancelled && s.Session.StartTime > now && !s.IsFull
                            && !kayitliDersler.Contains(s.Session.id)
                            && (herTur || turler.Contains(s.Session.ClassType))
                            && gecerli.Any(p => s.Session.StartTime.Date >= p.Package.StartDate && s.Session.StartTime.Date <= p.Package.EndDate))
                .ToList();

            return View(new MemberAccountViewModel
            {
                Customer = c,
                Packages = paketler,
                Upcoming = gelecek,
                Past = gecmis,
                Available = bos,
                CanBook = _settings.GetBool(StudioSettingKeys.CustomerSelfBooking, true),
                CanCancel = _settings.GetBool(StudioSettingKeys.CustomerSelfCancel, false)
            });
        }

        [HttpPost("hesabim/ders-ayirt/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int id, [FromServices] Bildirimci bildirimci)
        {
            var c = await CurrentCustomerAsync();
            if (c == null) return RedirectToAction(nameof(Login));
            var sonuc = _reservations.Book(id, c.id, byCustomer: true);
            if (sonuc.Success && sonuc.Id.HasValue) await bildirimci.KayitYapildiAsync(sonuc.Id.Value, musteriYapti: true);
            TempData[sonuc.Success ? "uyeMesaj" : "uyeHata"] = sonuc.Message;
            // Ders programı sayfasından geldiyse oraya döner
            var geldigi = Request.Headers.Referer.ToString();
            if (geldigi.Contains("/ders-programi", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(geldigi, UriKind.Absolute, out var u) && Url.IsLocalUrl(u.PathAndQuery))
                return LocalRedirect(u.PathAndQuery);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("hesabim/bildirim-eposta")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmailNotifications(bool acik, [FromServices] INotificationService bildirim)
        {
            var c = await CurrentCustomerAsync();
            if (c == null) return RedirectToAction(nameof(Login));
            var sonuc = bildirim.SetEmailNotifications(c.id, acik);
            TempData[sonuc.Success ? "uyeMesaj" : "uyeHata"] = sonuc.Message;
            return Redirect(Url.Action(nameof(Index)) + "#bildirimler");
        }

        [HttpPost("hesabim/iptal/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var c = await CurrentCustomerAsync();
            if (c == null) return RedirectToAction(nameof(Login));
            var kendi = (await _reservations.GetCustomerReservationsAsync(c.id)).Any(r => r.id == id);
            if (!kendi) return NotFound();
            var sonuc = _reservations.Cancel(id, deductLesson: false, byCustomer: true);
            TempData[sonuc.Success ? "uyeMesaj" : "uyeHata"] = sonuc.Message;
            return RedirectToAction(nameof(Index));
        }

        // ---------- Yardımcılar ----------

        private async Task<Customer?> CurrentCustomerAsync()
        {
            if (User.Identity?.IsAuthenticated != true || !User.IsInRole(AppRoles.Customer)) return null;
            if (!int.TryParse(_users.GetUserId(User), out var userId)) return null;
            var c = await _customers.GetByAppUserIdAsync(userId);
            return c is { IsActive: true } ? c : null;
        }

        /// <summary>Müşterinin giriş hesabını (AppUser) bulur, yoksa oluşturup müşteriye bağlar; "Musteri" rolünü verir.</summary>
        private async Task<AppUser?> EnsureMemberUserAsync(Customer c)
        {
            AppUser? user = c.AppUserId.HasValue ? await _users.FindByIdAsync(c.AppUserId.Value.ToString()) : null;
            if (user == null)
            {
                var userName = $"musteri{c.id}";
                user = await _users.FindByNameAsync(userName);
                if (user == null)
                {
                    // Gerçek e-posta Customer tablosunda; Identity'de çakışma olmasın diye sabit bir iç adres kullanılır
                    user = new AppUser
                    {
                        UserName = userName,
                        Email = $"{userName}@uye.marvelpilatesstudio.com",
                        EmailConfirmed = true,
                        Name = c.FullName,
                        Surname = string.Empty,
                        ImageUrl = string.Empty,
                        Gender = string.Empty
                    };
                    var olustur = await _users.CreateAsync(user);
                    if (!olustur.Succeeded)
                    {
                        _logger.LogError("Üye hesabı oluşturulamadı (müşteri {Id}): {Hatalar}", c.id, string.Join("; ", olustur.Errors.Select(e => e.Description)));
                        return null;
                    }
                }
                var bagla = _customers.LinkAppUser(c.id, user.Id);
                if (!bagla.Success)
                {
                    _logger.LogError("Üye hesabı müşteriye bağlanamadı (müşteri {Id}): {Mesaj}", c.id, bagla.Message);
                    return null;
                }
            }

            // Yönetici hesabı üye girişiyle kullanılamaz
            if (await _users.IsInRoleAsync(user, AppRoles.Admin)) return null;

            if (!await _roles.RoleExistsAsync(AppRoles.Customer))
                await _roles.CreateAsync(new AppRole { Name = AppRoles.Customer });
            if (!await _users.IsInRoleAsync(user, AppRoles.Customer))
                await _users.AddToRoleAsync(user, AppRoles.Customer);
            return user;
        }
    }
}
