using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using Mps2024.Project.WEB.UI.Models;
using Mps2024.Project.WEB.UI.Services;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>Sitede herkese açık haftalık ders programı (/ders-programi). Üye ise buradan derse kayıt olabilir.</summary>
    public class ProgramController : Controller
    {
        /// <summary>Kaç hafta ilerisi gösterilebilir.</summary>
        private const int MaxWeeksAhead = 4;

        private readonly IClassSessionService _sessions;
        private readonly ICustomerService _customers;
        private readonly IPackageService _packages;
        private readonly IReservationService _reservations;
        private readonly IStudioSettingService _settings;
        private readonly UserManager<AppUser> _users;

        public ProgramController(IClassSessionService sessions, ICustomerService customers, IPackageService packages,
            IReservationService reservations, IStudioSettingService settings, UserManager<AppUser> users)
        {
            _sessions = sessions;
            _customers = customers;
            _packages = packages;
            _reservations = reservations;
            _settings = settings;
            _users = users;
        }


        [HttpGet("ders-programi")]
        public async Task<IActionResult> Index(int hafta = 0)
        {
            hafta = Math.Clamp(hafta, 0, MaxWeeksAhead - 1);
            var now = StudioClock.Now;
            var basla = StudioClock.WeekStart(now).AddDays(7 * hafta);
            var dersler = (await _sessions.GetSessionsAsync(basla, basla.AddDays(7)))
                .Where(s => !s.Session.IsCancelled && s.Session.StartTime > now)
                .ToList();

            var model = new ProgramViewModel
            {
                WeekIndex = hafta,
                MaxWeeks = MaxWeeksAhead,
                WeekStart = basla,
                Sessions = dersler
            };

            // Üye girişi yapılmışsa: kayıtlı olduğu dersler ve kayıt olabileceği ders türleri
            var musteri = await CurrentCustomerAsync();
            if (musteri != null)
            {
                var kayitlar = await _reservations.GetCustomerReservationsAsync(musteri.id);
                var gecerli = _packages.GetCustomerPackages(musteri.id).Where(p => p.IsUsable).ToList();
                model.IsMember = true;
                model.CanBook = _settings.GetBool(StudioSettingKeys.CustomerSelfBooking, true) && gecerli.Count > 0;
                model.BookedSessionIds = kayitlar.Where(r => r.Status != ReservationStatus.Cancelled).Select(r => r.ClassSessionId).ToHashSet();
                model.BookableSessionIds = _packages.GetBookableSessionIds(gecerli, dersler);
            }

            return View(model);
        }

        private Task<Customer?> CurrentCustomerAsync() => _customers.GetCurrentMemberAsync(_users, User);
    }
}
