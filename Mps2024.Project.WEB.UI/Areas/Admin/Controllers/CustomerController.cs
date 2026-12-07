using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CustomerController : PanelControllerBase
    {
        private readonly ICustomerService _customers;
        private readonly IPackageService _packages;
        private readonly IReservationService _reservations;
        private readonly IStudioSettingService _settings;

        public CustomerController(ICustomerService customers, IPackageService packages, IReservationService reservations, IStudioSettingService settings)
        {
            _customers = customers;
            _packages = packages;
            _reservations = reservations;
            _settings = settings;
        }

        [HttpGet("panel/musteriler")]
        public async Task<IActionResult> Index(string? q, bool pasif = false)
        {
            ViewBag.Q = q;
            ViewBag.Pasif = pasif;
            var list = await _customers.GetAllAsync(onlyActive: !pasif, search: q);
            return View(list);
        }

        [HttpGet("panel/musteriler/yeni")]
        public IActionResult Create()
        {
            return View("Form", new CustomerFormModel());
        }

        [HttpPost("panel/musteriler/yeni")]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CustomerFormModel model)
        {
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
            return View(new CustomerDetailViewModel
            {
                Customer = c,
                Packages = _packages.GetCustomerPackages(id),
                Reservations = await _reservations.GetCustomerReservationsAsync(id),
                Definitions = await _packages.GetDefinitionsAsync(onlyActive: true),
                CurrentConsentVersion = _settings.Get(StudioSettingKeys.HealthConsentVersion, "1")
            });
        }

        [HttpGet("panel/musteriler/{id:int}/duzenle")]
        public IActionResult Edit(int id)
        {
            var c = _customers.GetById(id);
            if (c == null) return NotFound();
            return View("Form", new CustomerFormModel
            {
                Id = c.id,
                FullName = c.FullName,
                Phone = c.Phone,
                Email = c.Email,
                Address = c.Address,
                AdminNote = c.AdminNote,
                KvkkInformed = c.KvkkInformedAt.HasValue,
                HasHealthConsent = c.HealthConsentGiven,
                HeightCm = c.HeightCm,
                WeightKg = FormParse.Yaz(c.WeightKg),
                HealthNote = c.HealthNote
            });
        }

        [HttpPost("panel/musteriler/{id:int}/duzenle")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, CustomerFormModel model)
        {
            var mevcut = _customers.GetById(id);
            if (mevcut == null) return NotFound();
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
            Bildir(_customers.GiveHealthConsent(id, method));
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/riza-geri-al")]
        [ValidateAntiForgeryToken]
        public IActionResult RevokeConsent(int id)
        {
            Bildir(_customers.RevokeHealthConsent(id));
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/durum")]
        [ValidateAntiForgeryToken]
        public IActionResult SetActive(int id, bool aktif)
        {
            Bildir(_customers.SetActive(id, aktif));
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost("panel/musteriler/{id:int}/paket-sat")]
        [ValidateAntiForgeryToken]
        public IActionResult SellPackage(int id, int definitionId, DateTime? startDate, string? paidAmount, string? note)
        {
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
            Bildir(_packages.CancelPackage(packageId));
            return RedirectToAction(nameof(Detail), new { id = customerId });
        }

        [HttpPost("panel/musteri-paketleri/{packageId:int}/bitis")]
        [ValidateAntiForgeryToken]
        public IActionResult ChangeEndDate(int packageId, int customerId, DateTime? endDate)
        {
            if (endDate == null) Hata("Yeni bitiş tarihini seçin.");
            else Bildir(_packages.ChangeEndDate(packageId, endDate.Value));
            return RedirectToAction(nameof(Detail), new { id = customerId });
        }
    }
}
