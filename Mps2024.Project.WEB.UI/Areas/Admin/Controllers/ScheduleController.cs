using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;
using Mps2024.Project.WEB.UI.Services;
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
        private readonly ILessonPlanService _plans;
        private readonly IPackageService _packages;
        private readonly PanelYetki _yetki;

        public ScheduleController(IClassSessionService sessions, IReservationService reservations, ICustomerService customers,
            IInstructorService instructors, IStudioSettingService settings, ILessonPlanService plans, IPackageService packages, PanelYetki yetki)
        {
            _plans = plans;
            _packages = packages;
            _yetki = yetki;
            _sessions = sessions;
            _reservations = reservations;
            _customers = customers;
            _instructors = instructors;
            _settings = settings;
        }

        [HttpGet("panel/ders-takvimi")]
        public async Task<IActionResult> Index(DateTime? tarih, bool benim = false)
        {
            var hafta = StudioClock.WeekStart(tarih ?? StudioClock.Today);
            var dersler = await _sessions.GetSessionsAsync(hafta, hafta.AddDays(7));
            if (benim && _yetki.EgitmenId.HasValue) dersler = dersler.Where(d => d.Session.InstructorId == _yetki.EgitmenId).ToList();
            // Her kaydın paketindeki dersler: kaçıncı ders, kaç ders kaldı, diğer tarihler
            var paketIdleri = dersler.SelectMany(d => d.ActiveReservations).Where(r => r.CustomerPackageId.HasValue)
                .Select(r => r.CustomerPackageId!.Value).Distinct().ToList();
            var paketler = paketIdleri.Select(id => _packages.GetCustomerPackage(id)).Where(p => p != null).ToDictionary(p => p!.Package.id, p => p!);
            ViewBag.Benim = benim;
            return View(new ScheduleViewModel
            {
                WeekStart = hafta,
                Sessions = dersler,
                PackageLessons = _plans.GetPackageLessons(paketIdleri),
                Packages = paketler,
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
            if (!_yetki.DersEkler) { Hata("Ders eklemek için eğitmen kaydınızın panel hesabınıza bağlı olması gerekir (yönetici: Eğitmenler)."); return RedirectToAction(nameof(Index)); }
            // Eğitmen yalnız kendi adına ders ekler
            if (!_yetki.Yonetici) model.InstructorId = _yetki.EgitmenId;
            var s = new ClassSession
            {
                ClassType = model.ClassType,
                InstructorId = model.InstructorId,
                StartTime = model.Date.Value.Date + model.Time.Value,
                DurationMinutes = model.DurationMinutes,
                Capacity = model.Capacity,
                IsPrivate = model.IsPrivate,
                ShowAsFull = model.ShowAsFull,
                Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim()
            };

            // Aynı saatte başka ders varsa önce uyarı (her hafta için)
            if (!model.Onay)
            {
                var sure = model.DurationMinutes > 0 ? model.DurationMinutes : _settings.GetInt(StudioSettingKeys.DefaultDurationMinutes, 50);
                var items = Enumerable.Range(0, Math.Clamp(model.Weeks, 1, 52))
                    .Select(i => s.StartTime.AddDays(7 * i))
                    .Select(t => new LessonPlanItem { StartTime = t, Conflicts = _plans.FindConflicts(t, sure) })
                    .ToList();
                if (items.Any(i => i.Conflicts.Count > 0))
                    return CakismaEkrani("Ders ekleme: saat çakışması", items, Url.Action(nameof(Add))!, Url.Action(nameof(Index), new { tarih = s.StartTime.ToString("yyyy-MM-dd") })!, model);
            }
            Bildir(model.Weeks > 1 ? _sessions.AddWeekly(s, model.Weeks) : _sessions.Add(s));
            return RedirectToAction(nameof(Index), new { tarih = s.StartTime.ToString("yyyy-MM-dd") });
        }

        [HttpGet("panel/dersler/{id:int}/duzenle")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = _sessions.GetById(id);
            if (s == null) return NotFound();
            if (!_yetki.DersDuzenler(s)) { Hata(YetkiYok); return RedirectToAction(nameof(Index), new { tarih = s.StartTime.ToString("yyyy-MM-dd") }); }
            ViewBag.Instructors = await _instructors.GetAllAsync();
            ViewBag.Detay = (await _sessions.GetSessionsAsync(s.StartTime, s.StartTime.AddTicks(1))).FirstOrDefault(x => x.Session.id == id);
            return View(new SessionFormModel
            {
                Id = s.id,
                ClassType = s.ClassType,
                InstructorId = s.InstructorId,
                Date = s.StartTime.Date,
                Time = s.StartTime.TimeOfDay,
                DurationMinutes = s.DurationMinutes,
                Capacity = s.Capacity,
                IsPrivate = s.IsPrivate,
                ShowAsFull = s.ShowAsFull,
                Note = s.Note
            });
        }

        [HttpPost("panel/dersler/{id:int}/duzenle")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SessionFormModel model)
        {
            var mevcut = _sessions.GetById(id);
            if (mevcut == null) return NotFound();
            if (!_yetki.DersDuzenler(mevcut)) { Hata(YetkiYok); return RedirectToAction(nameof(Index)); }
            // Eğitmen dersi başka eğitmene veremez
            if (!_yetki.Yonetici) model.InstructorId = mevcut.InstructorId;
            if (model.Date == null || model.Time == null)
            {
                Hata("Tarih ve saat gerekli.");
                ViewBag.Instructors = await _instructors.GetAllAsync();
                return View(model);
            }
            var start = model.Date.Value.Date + model.Time.Value;
            var sure = model.DurationMinutes > 0 ? model.DurationMinutes : mevcut.DurationMinutes;
            if (!model.Onay && (start != mevcut.StartTime || sure != mevcut.DurationMinutes))
            {
                // Kayıtlı müşterilerin aynı saatteki başka dersleri de çakışma sayılır
                var musteriler = (await _sessions.GetSessionsAsync(mevcut.StartTime, mevcut.StartTime.AddTicks(1)))
                    .Where(x => x.Session.id == id).SelectMany(x => x.ActiveReservations).Select(r => r.CustomerId).ToList();
                var cakisma = _plans.FindConflicts(start, sure, new[] { id });
                foreach (var m in musteriler)
                    cakisma.AddRange(_plans.FindConflicts(start, sure, new[] { id }, m).Where(c => c.SameCustomer));
                if (cakisma.Count > 0)
                {
                    model.Id = id;
                    return CakismaEkrani("Ders düzenleme: saat çakışması",
                        new() { new LessonPlanItem { StartTime = start, Conflicts = cakisma.GroupBy(c => c.SessionId).Select(g => g.OrderByDescending(c => c.SameCustomer).First()).ToList() } },
                        Url.Action(nameof(Edit), new { id })!, Url.Action(nameof(Edit), new { id })!, model);
                }
            }
            var sonuc = _sessions.Update(new ClassSession
            {
                id = id,
                ClassType = model.ClassType,
                InstructorId = model.InstructorId,
                StartTime = start,
                DurationMinutes = model.DurationMinutes,
                Capacity = model.Capacity,
                IsPrivate = model.IsPrivate,
                ShowAsFull = model.ShowAsFull,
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
            var ders = _sessions.GetById(id);
            if (ders == null) return NotFound();
            if (!_yetki.DersDuzenler(ders)) { Hata(YetkiYok); return GeriDon(returnUrl, nameof(Index), "Schedule"); }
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
            var ders = _sessions.GetById(id);
            var musteri = customerId > 0 ? _customers.GetById(customerId) : null;
            if (customerId <= 0) Hata("Müşteri seçin.");
            else if (ders == null || musteri == null) Hata("Ders veya müşteri bulunamadı.");
            else if (!_yetki.KayitDuzenler(ders.InstructorId, musteri.InstructorId)) Hata(YetkiYok);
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
            if (!KayitYetkisi(id)) return GeriDon(returnUrl, nameof(Index), "Schedule");
            Bildir(_reservations.SetStatus(id, durum));
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }

        [HttpPost("panel/rezervasyonlar/{id:int}/iptal")]
        [ValidateAntiForgeryToken]
        public IActionResult CancelReservation(int id, bool dussun, string? returnUrl)
        {
            if (!KayitYetkisi(id)) return GeriDon(returnUrl, nameof(Index), "Schedule");
            Bildir(_reservations.Cancel(id, dussun));
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }

        [HttpPost("panel/rezervasyonlar/{id:int}/paketten-dus")]
        [ValidateAntiForgeryToken]
        public IActionResult SetDeducts(int id, bool dussun, string? returnUrl)
        {
            if (!KayitYetkisi(id)) return GeriDon(returnUrl, nameof(Index), "Schedule");
            Bildir(_reservations.SetDeducts(id, dussun));
            return GeriDon(returnUrl, nameof(Index), "Schedule");
        }
    
        private bool KayitYetkisi(int reservationId)
        {
            var sahip = _plans.GetReservationOwners(reservationId);
            if (sahip != null && _yetki.KayitDuzenler(sahip.Value.SessionInstructorId, sahip.Value.CustomerInstructorId)) return true;
            Hata(sahip == null ? "Kayıt bulunamadı." : YetkiYok);
            return false;
        }

        /// <summary>Çakışma uyarısı: aynı form "Onay = true" ile yeniden gönderilebilir.</summary>
        private IActionResult CakismaEkrani(string baslik, List<LessonPlanItem> items, string action, string geri, SessionFormModel m)
        {
            var engel = items.Any(i => i.Conflicts.Any(c => c.SameCustomer));
            return View("~/Areas/Admin/Views/Shared/CakismaOnay.cshtml", new CakismaOnayModel
            {
                Baslik = baslik,
                Mesaj = engel
                    ? "Bu derse kayıtlı bir müşterinin aynı saatte başka dersi var; önce o dersi taşıyın ya da başka saat seçin."
                    : "Seçilen saatte başka ders var. Yine de kaydetmek istiyor musunuz?",
                FormAction = action,
                GeriUrl = geri,
                Engel = engel,
                Items = items,
                Alanlar = new()
                {
                    new("ClassType", m.ClassType.ToString()),
                    new("InstructorId", m.InstructorId?.ToString() ?? ""),
                    new("Date", m.Date?.ToString("yyyy-MM-dd") ?? ""),
                    new("Time", m.Time?.ToString(@"hh\:mm") ?? ""),
                    new("DurationMinutes", m.DurationMinutes.ToString()),
                    new("Capacity", m.Capacity.ToString()),
                    new("Weeks", m.Weeks.ToString()),
                    new("IsPrivate", m.IsPrivate ? "true" : "false"),
                    new("ShowAsFull", m.ShowAsFull ? "true" : "false"),
                    new("Note", m.Note ?? ""),
                    new("Onay", "true")
                }
            });
        }
    }
}
