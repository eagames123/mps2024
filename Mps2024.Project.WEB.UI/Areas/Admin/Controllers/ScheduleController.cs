using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;
using Mps2024.Project.WEB.UI.Services.Bildirim;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Haftalık ders takvimi, derse kayıt, yoklama ve iptal.</summary>
    [Area("Admin")]
    public class ScheduleController : PanelControllerBase
    {
        private readonly IClassSessionService _sessions;
        private readonly IReservationService _reservations;
        private readonly ICustomerService _customers;
        private readonly IInstructorService _instructors;
        private readonly IStudioSettingService _settings;

        public ScheduleController(IClassSessionService sessions, IReservationService reservations, ICustomerService customers,
            IInstructorService instructors, IStudioSettingService settings)
        {
            _sessions = sessions;
            _reservations = reservations;
            _customers = customers;
            _instructors = instructors;
            _settings = settings;
        }

        private static DateTime Pazartesi(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));

        [HttpGet("panel/ders-takvimi")]
        public async Task<IActionResult> Index(DateTime? tarih)
        {
            var hafta = Pazartesi(tarih ?? StudioClock.Today);
            return View(new ScheduleViewModel
            {
                WeekStart = hafta,
                Sessions = await _sessions.GetSessionsAsync(hafta, hafta.AddDays(7)),
                Customers = await _customers.GetAllAsync(onlyActive: true),
                Instructors = await _instructors.GetAllAsync(onlyActive: true),
                NewSession = new SessionFormModel
                {
                    Date = StudioClock.Today < hafta ? hafta : StudioClock.Today,
                    Time = new TimeSpan(10, 0, 0),
                    Capacity = _settings.GetInt(StudioSettingKeys.DefaultCapacity, 3),
                    DurationMinutes = _settings.GetInt(StudioSettingKeys.DefaultDurationMinutes, 50)
                }
            });
        }

        [HttpPost("panel/ders-takvimi/ekle")]
        [ValidateAntiForgeryToken]
        public IActionResult Add(SessionFormModel model)
        {
            if (model.Date == null || model.Time == null)
            {
                Hata("Tarih ve saat gerekli.");
                return RedirectToAction(nameof(Index));
            }
            var s = new ClassSession
            {
                ClassType = model.ClassType,
                InstructorId = model.InstructorId,
                StartTime = model.Date.Value.Date + model.Time.Value,
                DurationMinutes = model.DurationMinutes,
                Capacity = model.Capacity,
                Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim()
            };
            Bildir(model.Weeks > 1 ? _sessions.AddWeekly(s, model.Weeks) : _sessions.Add(s));
            return RedirectToAction(nameof(Index), new { tarih = s.StartTime.ToString("yyyy-MM-dd") });
        }

        [HttpGet("panel/dersler/{id:int}/duzenle")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = _sessions.GetById(id);
            if (s == null) return NotFound();
            ViewBag.Instructors = await _instructors.GetAllAsync();
            return View(new SessionFormModel
            {
                Id = s.id,
                ClassType = s.ClassType,
                InstructorId = s.InstructorId,
                Date = s.StartTime.Date,
                Time = s.StartTime.TimeOfDay,
                DurationMinutes = s.DurationMinutes,
                Capacity = s.Capacity,
                Note = s.Note
            });
        }

        [HttpPost("panel/dersler/{id:int}/duzenle")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SessionFormModel model)
        {
            if (model.Date == null || model.Time == null)
            {
                Hata("Tarih ve saat gerekli.");
                ViewBag.Instructors = await _instructors.GetAllAsync();
                return View(model);
            }
            var start = model.Date.Value.Date + model.Time.Value;
            var sonuc = _sessions.Update(new ClassSession
            {
                id = id,
                ClassType = model.ClassType,
                InstructorId = model.InstructorId,
                StartTime = start,
                DurationMinutes = model.DurationMinutes,
                Capacity = model.Capacity,
                Note = model.Note
            });
            Bildir(sonuc);
            if (!sonuc.Success)
            {
                ViewBag.Instructors = await _instructors.GetAllAsync();
                return View(model);
            }
            return RedirectToAction(nameof(Index), new { tarih = start.ToString("yyyy-MM-dd") });
        }

        [HttpPost("panel/dersler/{id:int}/iptal")]
        [ValidateAntiForgeryToken]
        public IActionResult CancelSession(int id, string? returnUrl,
            [FromServices] INotificationService bildirimVerisi, [FromServices] Bildirimci bildirimci)
        {
            // Kayıtlılar iptalden önce alınır (iptal sonrası kayıtlar "İptal" olur)
            var kayitlilar = bildirimVerisi.GetActiveReservations(id);
            var sonuc = _sessions.Cancel(id);
            Bildir(sonuc);
            if (sonuc.Success) bildirimci.DersIptalEdildi(kayitlilar);
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }

        [HttpPost("panel/dersler/{id:int}/kayit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int id, int customerId, bool paketsiz, string? returnUrl, [FromServices] Bildirimci bildirimci)
        {
            if (customerId <= 0) Hata("Müşteri seçin.");
            else
            {
                var sonuc = _reservations.Book(id, customerId, withoutPackage: paketsiz);
                Bildir(sonuc);
                if (sonuc.Success && sonuc.Id.HasValue) await bildirimci.KayitYapildiAsync(sonuc.Id.Value, musteriYapti: false);
            }
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }

        [HttpPost("panel/rezervasyonlar/{id:int}/yoklama")]
        [ValidateAntiForgeryToken]
        public IActionResult Attendance(int id, ReservationStatus durum, string? returnUrl)
        {
            Bildir(_reservations.SetStatus(id, durum));
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }

        [HttpPost("panel/rezervasyonlar/{id:int}/iptal")]
        [ValidateAntiForgeryToken]
        public IActionResult CancelReservation(int id, bool dussun, string? returnUrl)
        {
            Bildir(_reservations.Cancel(id, dussun));
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }

        [HttpPost("panel/rezervasyonlar/{id:int}/paketten-dus")]
        [ValidateAntiForgeryToken]
        public IActionResult SetDeducts(int id, bool dussun, string? returnUrl)
        {
            Bildir(_reservations.SetDeducts(id, dussun));
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }
    }
}
