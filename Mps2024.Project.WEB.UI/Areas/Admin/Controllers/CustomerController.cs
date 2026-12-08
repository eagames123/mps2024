using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;
using Mps2024.Project.WEB.UI.Services;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CustomerController : PanelControllerBase
    {
        private readonly ICustomerService _customers;
        private readonly IPackageService _packages;
        private readonly IReservationService _reservations;
        private readonly IStudioSettingService _settings;
        private readonly IInstructorService _instructors;
        private readonly ILessonPlanService _plans;
        private readonly PanelYetki _yetki;

        public CustomerController(ICustomerService customers, IPackageService packages, IReservationService reservations, IStudioSettingService settings,
            IInstructorService instructors, ILessonPlanService plans, PanelYetki yetki)
        {
            _customers = customers;
            _packages = packages;
            _reservations = reservations;
            _settings = settings;
            _instructors = instructors;
            _plans = plans;
            _yetki = yetki;
        }

        /// <summary>Liste: eğitmen, şu anki paket, kaçıncı derste, kalan ders, sonraki ders, durum. egitmen: 0 = eğitmeni olmayanlar.</summary>
        [HttpGet("panel/musteriler")]
        public async Task<IActionResult> Index(string? q, bool pasif = false, int? egitmen = null)
        {
            // Eğitmen ilk açışta kendi müşterilerini görür ("Tümü" ile hepsini)
            if (egitmen == null && !Request.Query.ContainsKey("egitmen") && _yetki.EgitmenId.HasValue) egitmen = _yetki.EgitmenId;
            ViewBag.Q = q;
            ViewBag.Pasif = pasif;
            ViewBag.Egitmen = egitmen;
            var egitmenler = await _instructors.GetAllAsync();
            ViewBag.Instructors = egitmenler;

            var list = await _customers.GetAllAsync(onlyActive: !pasif, search: q);
            if (egitmen == 0) list = list.Where(c => c.InstructorId == null).ToList();
            else if (egitmen > 0) list = list.Where(c => c.InstructorId == egitmen).ToList();

            var ids = list.Select(c => c.id).ToList();
            var paketler = _packages.GetCurrentPackages(ids);
            var dersler = _plans.GetPackageLessons(paketler.Values.Select(p => p.Package.id));
            var adlar = egitmenler.ToDictionary(i => i.id, i => i.FullName);
            var now = Mps2024.Project.Business.StudioClock.Now;

            return View(list.Select(c =>
            {
                paketler.TryGetValue(c.id, out var p);
                var pd = p != null && dersler.TryGetValue(p.Package.id, out var l) ? l : new();
                return new CustomerListRow
                {
                    Customer = c,
                    InstructorName = c.InstructorId.HasValue && adlar.TryGetValue(c.InstructorId.Value, out var ad) ? ad : null,
                    Package = p,
                    DoneLessons = pd.Count(x => x.StartTime <= now && x.Status != ReservationStatus.Cancelled),
                    NextLesson = pd.Where(x => x.StartTime > now && x.Status == ReservationStatus.Reserved).Select(x => (DateTime?)x.StartTime).FirstOrDefault()
                };
            }).ToList());
        }

        [HttpGet("panel/musteriler/yeni")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Instructors = await _instructors.GetAllAsync(onlyActive: true);
            return View("Form", new CustomerFormModel { InstructorId = _yetki.EgitmenId });
        }

        [HttpPost("panel/musteriler/yeni")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustomerFormModel model)
        {
            // Eğitmenin eklediği müşteri onun müşterisi olur
            if (!_yetki.Yonetici) model.InstructorId = _yetki.EgitmenId;
            ViewBag.Instructors = await _instructors.GetAllAsync(onlyActive: true);
            if (!FormParse.TryDecimal(model.WeightKg, out var kilo))
                ModelState.AddModelError(nameof(model.WeightKg), "Kiloyu sayı olarak yazın (örn. 62,5).");
            if (!ModelState.IsValid) return View("Form", model);

            var now = StudioClock.Now;
            var customer = new Customer
            {
                FullName = model.FullName,
                Phone = model.Phone,
                Email = model.Email,
                Address = model.Address,
                AdminNote = model.AdminNote,
                InstructorId = model.InstructorId,
                KvkkInformedAt = model.KvkkInformed ? now : null,
                HealthConsentGiven = model.HealthConsentGiven,
                HealthConsentMethod = model.HealthConsentGiven ? model.HealthConsentMethod : null,
                HeightCm = model.HeightCm,
                WeightKg = kilo,
                HealthNote = model.HealthNote
            };
            var sonuc = _customers.Add(customer);
            Bildir(sonuc);
            if (!sonuc.Success) return View("Form", model);
            return RedirectToAction(nameof(Detail), new { id = sonuc.Id });
        }

        [HttpGet("panel/musteriler/{id:int}")]
        public async Task<IActionResult> Detail(int id)
        {
            var c = _customers.GetById(id);
            if (c == null) return NotFound();
            var paketler = _packages.GetCustomerPackages(id);
            return View(new CustomerDetailViewModel
            {
                Customer = c,
                Packages = paketler,
                PackageLessons = _plans.GetPackageLessons(paketler.Select(p => p.Package.id)),
                Instructors = await _instructors.GetAllAsync(),
                CanEdit = _yetki.MusteriDuzenler(c),
                Reservations = await _reservations.GetCustomerReservationsAsync(id),
                Definitions = await _packages.GetDefinitionsAsync(onlyActive: true),
                CurrentConsentVersion = _settings.Get(StudioSettingKeys.HealthConsentVersion, "1")
            });
        }

        [HttpGet("panel/musteriler/{id:int}/duzenle")]
        public async Task<IActionResult> Edit(int id)
        {
            var c = _customers.GetById(id);
            if (c == null) return NotFound();
            if (!_yetki.MusteriDuzenler(c)) { Hata(YetkiYok); return RedirectToAction(nameof(Detail), new { id }); }
            ViewBag.Instructors = await _instructors.GetAllAsync();
            return View("Form", new CustomerFormModel
            {
                Id = c.id,
                FullName = c.FullName,
                Phone = c.Phone,
                Email = c.Email,
                Address = c.Address,
                AdminNote = c.AdminNote,
                InstructorId = c.InstructorId,
                KvkkInformed = c.KvkkInformedAt.HasValue,
                HasHealthConsent = c.HealthConsentGiven,
                HeightCm = c.HeightCm,
                WeightKg = FormParse.Yaz(c.WeightKg),
                HealthNote = c.HealthNote
            });
        }

        [HttpPost("panel/musteriler/{id:int}/duzenle")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CustomerFormModel model)
        {
            var mevcut = _customers.GetById(id);
            if (mevcut == null) return NotFound();
            if (!_yetki.MusteriDuzenler(mevcut)) { Hata(YetkiYok); return RedirectToAction(nameof(Detail), new { id }); }
            // Sorumlu eğitmeni yalnız yönetici değiştirir
            if (!_yetki.Yonetici) model.InstructorId = mevcut.InstructorId;
            ViewBag.Instructors = await _instructors.GetAllAsync();
            model.Id = id;
            model.HasHealthConsent = mevcut.HealthConsentGiven;
            if (!FormParse.TryDecimal(model.WeightKg, out var kilo))
                ModelState.AddModelError(nameof(model.WeightKg), "Kiloyu sayı olarak yazın (örn. 62,5).");
            if (!ModelState.IsValid) return View("Form", model);

            var sonuc = _customers.Update(new Customer
            {
                id = id,
                FullName = model.FullName,
                Phone = model.Phone,
                Email = model.Email,
                Address = model.Address,
                AdminNote = model.AdminNote,
                InstructorId = model.InstructorId,
                KvkkInformedAt = model.KvkkInformed ? (mevcut.KvkkInformedAt ?? StudioClock.Now) : null,
                HeightCm = model.HeightCm,
                WeightKg = kilo,
                HealthNote = model.HealthNote
            });
            Bildir(sonuc);
            if (!sonuc.Success) return View("Form", model);
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/riza-ver")]
        [ValidateAntiForgeryToken]
        public IActionResult GiveConsent(int id, string method)
        {
            if (!MusteriYetkisi(id)) return RedirectToAction(nameof(Detail), new { id = id });
            Bildir(_customers.GiveHealthConsent(id, method));
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/riza-geri-al")]
        [ValidateAntiForgeryToken]
        public IActionResult RevokeConsent(int id)
        {
            if (!MusteriYetkisi(id)) return RedirectToAction(nameof(Detail), new { id = id });
            Bildir(_customers.RevokeHealthConsent(id));
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/durum")]
        [ValidateAntiForgeryToken]
        public IActionResult SetActive(int id, bool aktif)
        {
            if (!MusteriYetkisi(id)) return RedirectToAction(nameof(Detail), new { id = id });
            Bildir(_customers.SetActive(id, aktif));
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/paket-sat")]
        [ValidateAntiForgeryToken]
        public IActionResult SellPackage(int id, int definitionId, DateTime? startDate, string? paidAmount, string? note)
        {
            if (!MusteriYetkisi(id)) return RedirectToAction(nameof(Detail), new { id = id });
            if (!FormParse.TryDecimal(paidAmount, out var tutar))
            {
                Hata("Ödenen tutarı sayı olarak yazın (örn. 2500 veya 2.500,00).");
            }
            else
            {
                Bildir(_packages.SellPackage(id, definitionId, startDate ?? StudioClock.Today, tutar, note));
            }
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteri-paketleri/{packageId:int}/iptal")]
        [ValidateAntiForgeryToken]
        public IActionResult CancelPackage(int packageId, int customerId)
        {
            if (!PaketYetkisi(packageId, out customerId)) return RedirectToAction(nameof(Detail), new { id = customerId });
            Bildir(_packages.CancelPackage(packageId));
            return RedirectToAction(nameof(Detail), new { id = customerId });
        }

        [HttpPost("panel/musteri-paketleri/{packageId:int}/bitis")]
        [ValidateAntiForgeryToken]
        public IActionResult ChangeEndDate(int packageId, int customerId, DateTime? endDate)
        {
            if (!PaketYetkisi(packageId, out customerId)) return RedirectToAction(nameof(Detail), new { id = customerId });
            if (endDate == null) Hata("Yeni bitiş tarihini seçin.");
            else Bildir(_packages.ChangeEndDate(packageId, endDate.Value));
            return RedirectToAction(nameof(Detail), new { id = customerId });
        }
    
        // ---------- Ders planlama ve tarih değiştirme ----------

        /// <summary>Müşteriye tarihleriyle toplu ders planlar (ör. her Pzt-Çar 10:00, 8 ders). Çakışma varsa önce uyarı ekranı.</summary>
        [HttpPost("panel/musteriler/{id:int}/ders-planla")]
        [ValidateAntiForgeryToken]
        public IActionResult PlanLessons(int id, LessonPlanFormModel model, [FromServices] Services.Bildirim.Bildirimci bildirimci)
        {
            if (!MusteriYetkisi(id)) return RedirectToAction(nameof(Detail), new { id });
            if (model.StartDate == null || model.Time == null)
            {
                Hata("İlk ders tarihi ve saati gerekli.");
                return RedirectToAction(nameof(Detail), new { id });
            }
            // Eğitmen yalnız kendi adına ders planlar
            if (!_yetki.Yonetici) model.InstructorId = _yetki.EgitmenId;

            var istek = new LessonPlanRequest
            {
                CustomerId = id,
                CustomerPackageId = model.CustomerPackageId,
                ClassType = model.ClassType,
                InstructorId = model.InstructorId,
                StartDate = model.StartDate.Value.Date,
                Time = model.Time.Value,
                Days = model.Days,
                Count = model.Count,
                DurationMinutes = model.DurationMinutes,
                Capacity = model.Capacity,
                IsPrivate = model.IsPrivate,
                Note = model.Note
            };
            var sonuc = _plans.Create(istek, model.Onay);
            if (sonuc.NeedsConfirmation || (!sonuc.Success && sonuc.Items.Count > 0))
            {
                var alanlar = new List<KeyValuePair<string, string>>
                {
                    new("CustomerPackageId", model.CustomerPackageId.ToString()),
                    new("ClassType", model.ClassType.ToString()),
                    new("InstructorId", model.InstructorId?.ToString() ?? ""),
                    new("StartDate", model.StartDate.Value.ToString("yyyy-MM-dd")),
                    new("Time", model.Time.Value.ToString(@"hh\:mm")),
                    new("Count", model.Count.ToString()),
                    new("DurationMinutes", model.DurationMinutes.ToString()),
                    new("Capacity", model.Capacity.ToString()),
                    new("IsPrivate", model.IsPrivate ? "true" : "false"),
                    new("Note", model.Note ?? ""),
                    new("Onay", "true")
                };
                alanlar.AddRange(model.Days.Select(d => new KeyValuePair<string, string>("Days", d.ToString())));
                return View("~/Areas/Admin/Views/Shared/CakismaOnay.cshtml", new CakismaOnayModel
                {
                    Baslik = "Ders planı: saat çakışması",
                    Mesaj = sonuc.Message,
                    FormAction = Url.Action(nameof(PlanLessons), new { id })!,
                    GeriUrl = Url.Action(nameof(Detail), new { id })!,
                    Alanlar = alanlar,
                    Items = sonuc.Items,
                    Engel = !sonuc.NeedsConfirmation
                });
            }
            Bildir(sonuc.ToOperationResult());
            if (sonuc.Success) bildirimci.DersPlanlandi(id, sonuc.Items.Select(i => i.StartTime).ToList(), model.ClassType);
            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>Planlanmış bir dersin tarih/saatini değiştirir (müşteri detayı ve ders takviminden).</summary>
        [HttpPost("panel/rezervasyonlar/{id:int}/tasi")]
        [ValidateAntiForgeryToken]
        public IActionResult MoveReservation(int id, DateTime? yeniTarih, TimeSpan? yeniSaat, bool onay, string? returnUrl,
            [FromServices] Services.Bildirim.Bildirimci bildirimci)
        {
            var sahip = _plans.GetReservationOwners(id);
            if (sahip == null) return NotFound();
            var donus = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Detail), new { id = sahip.Value.CustomerId })!;
            if (!_yetki.KayitDuzenler(sahip.Value.SessionInstructorId, sahip.Value.CustomerInstructorId))
            {
                Hata(YetkiYok);
                return LocalRedirect(donus);
            }
            if (yeniTarih == null || yeniSaat == null)
            {
                Hata("Yeni tarih ve saati seçin.");
                return LocalRedirect(donus);
            }
            var yeni = yeniTarih.Value.Date + yeniSaat.Value;
            var sonuc = _plans.MoveReservation(id, yeni, onay);
            if (sonuc.NeedsConfirmation || (!sonuc.Success && sonuc.Items.Count > 0))
            {
                return View("~/Areas/Admin/Views/Shared/CakismaOnay.cshtml", new CakismaOnayModel
                {
                    Baslik = "Ders taşıma: saat çakışması",
                    Mesaj = sonuc.Message,
                    FormAction = Url.Action(nameof(MoveReservation), new { id })!,
                    GeriUrl = donus,
                    Alanlar = new()
                    {
                        new("yeniTarih", yeni.ToString("yyyy-MM-dd")),
                        new("yeniSaat", yeni.ToString("HH:mm")),
                        new("returnUrl", donus),
                        new("onay", "true")
                    },
                    Items = sonuc.Items,
                    Engel = !sonuc.NeedsConfirmation
                });
            }
            Bildir(sonuc.ToOperationResult());
            if (sonuc.Success) bildirimci.DersTasindi(id, sonuc.Message);
            return LocalRedirect(donus);
        }

        private bool MusteriYetkisi(int customerId)
        {
            var c = _customers.GetById(customerId);
            if (c != null && _yetki.MusteriDuzenler(c)) return true;
            Hata(c == null ? "Müşteri bulunamadı." : YetkiYok);
            return false;
        }

        /// <summary>Paket işlemi: paketin müşterisi formdan değil paketten okunur.</summary>
        private bool PaketYetkisi(int packageId, out int customerId)
        {
            var p = _packages.GetCustomerPackage(packageId);
            customerId = p?.Package.CustomerId ?? 0;
            if (p == null) { Hata("Paket bulunamadı."); return false; }
            return MusteriYetkisi(customerId);
        }
    }
}
