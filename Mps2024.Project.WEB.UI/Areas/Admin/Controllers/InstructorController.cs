using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Eğitmenler (yalnız yönetici). E-posta + şifre verilirse eğitmene "Egitmen" rolünde panel hesabı açılır:
    /// eğitmen /giris-yap'tan girer, tüm müşteri ve dersleri görür, yalnız kendininkileri düzenler.
    /// Eğitmen pasife alınınca hesabı kilitlenir (giremez), aktif yapılınca açılır.
    /// </summary>
    [Authorize(Roles = AppRoles.Admin)] // site içeriği ve stüdyo tanımları yalnız yönetici
    [Area("Admin")]
    public class InstructorController : PanelControllerBase
    {
        private readonly IInstructorService _instructors;
        private readonly UserManager<AppUser> _users;
        private readonly RoleManager<AppRole> _roles;

        public InstructorController(IInstructorService instructors, UserManager<AppUser> users, RoleManager<AppRole> roles)
        {
            _instructors = instructors;
            _users = users;
            _roles = roles;
        }

        [HttpGet("panel/egitmenler")]
        public async Task<IActionResult> Index(int? id)
        {
            await ListeyiHazirla();
            var form = new InstructorFormModel();
            if (id.HasValue)
            {
                var i = _instructors.GetById(id.Value);
                if (i == null) return NotFound();
                var hesap = i.AppUserId.HasValue ? await _users.FindByIdAsync(i.AppUserId.Value.ToString()) : null;
                form = new InstructorFormModel
                {
                    Id = i.id, FullName = i.FullName, Phone = i.Phone, IsActive = i.IsActive,
                    Email = hesap?.Email, HasAccount = hesap != null
                };
            }
            return View(form);
        }

        [HttpPost("panel/egitmenler")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(InstructorFormModel model)
        {
            if (!ModelState.IsValid)
            {
                await ListeyiHazirla();
                return View("Index", model);
            }
            var i = new Instructor { id = model.Id, FullName = model.FullName, Phone = model.Phone, IsActive = model.IsActive };
            var sonuc = model.Id > 0 ? _instructors.Update(i) : _instructors.Add(i);
            if (!sonuc.Success || sonuc.Id == null)
            {
                Bildir(sonuc);
                await ListeyiHazirla();
                return View("Index", model);
            }

            var hesapHatasi = await HesabiAyarla(sonuc.Id.Value, model);
            if (hesapHatasi != null)
            {
                Hata(sonuc.Message + " Ancak panel hesabı: " + hesapHatasi);
                return RedirectToAction(nameof(Index), new { id = sonuc.Id });
            }
            Bildir(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Panel hesabını oluşturur/günceller. Hata yoksa null döner.</summary>
        private async Task<string?> HesabiAyarla(int instructorId, InstructorFormModel model)
        {
            var egitmen = _instructors.GetById(instructorId)!;
            var email = model.Email?.Trim().ToLowerInvariant();
            var hesap = egitmen.AppUserId.HasValue ? await _users.FindByIdAsync(egitmen.AppUserId.Value.ToString()) : null;

            if (hesap == null)
            {
                if (string.IsNullOrEmpty(email)) return null; // panel girişi istenmedi
                if (string.IsNullOrEmpty(model.Password)) return "yeni hesap için şifre yazın.";
                if (await _users.FindByEmailAsync(email) != null) return "bu e-posta başka bir hesapta kullanılıyor.";

                hesap = new AppUser { UserName = email, Email = email, EmailConfirmed = true, Name = egitmen.FullName };
                var olustur = await _users.CreateAsync(hesap, model.Password);
                if (!olustur.Succeeded) return Hatalar(olustur);
                if (!await _roles.RoleExistsAsync(AppRoles.Instructor))
                    await _roles.CreateAsync(new AppRole { Name = AppRoles.Instructor });
                await _users.AddToRoleAsync(hesap, AppRoles.Instructor);
                var bagla = _instructors.LinkAppUser(instructorId, hesap.Id);
                if (!bagla.Success) return bagla.Message;
            }
            else
            {
                if (!string.IsNullOrEmpty(email) && !string.Equals(email, hesap.Email, StringComparison.OrdinalIgnoreCase))
                {
                    var baska = await _users.FindByEmailAsync(email);
                    if (baska != null && baska.Id != hesap.Id) return "bu e-posta başka bir hesapta kullanılıyor.";
                    hesap.Email = email;
                    hesap.UserName = email;
                    hesap.EmailConfirmed = true;
                    var guncelle = await _users.UpdateAsync(hesap);
                    if (!guncelle.Succeeded) return Hatalar(guncelle);
                }
                if (!string.IsNullOrEmpty(model.Password))
                {
                    var token = await _users.GeneratePasswordResetTokenAsync(hesap);
                    var sifre = await _users.ResetPasswordAsync(hesap, token, model.Password);
                    if (!sifre.Succeeded) return Hatalar(sifre);
                }
            }

            // Pasif eğitmen giriş yapamaz (süresiz kilit); aktif olunca kilit kalkar
            await _users.SetLockoutEnabledAsync(hesap, true);
            await _users.SetLockoutEndDateAsync(hesap, egitmen.IsActive ? null : DateTimeOffset.MaxValue);
            if (!egitmen.IsActive) await _users.UpdateSecurityStampAsync(hesap); // açık oturumu da düşür
            return null;
        }

        private async Task ListeyiHazirla()
        {
            var liste = await _instructors.GetAllAsync();
            ViewBag.List = liste;
            var hesaplar = new Dictionary<int, string>();
            foreach (var i in liste.Where(x => x.AppUserId.HasValue))
            {
                var u = await _users.FindByIdAsync(i.AppUserId!.Value.ToString());
                if (u?.Email != null) hesaplar[i.id] = u.Email;
            }
            ViewBag.Accounts = hesaplar;
        }

        private static string Hatalar(IdentityResult r) => string.Join(" ", r.Errors.Select(e => e.Code switch
        {
            "PasswordTooShort" => "Şifre en az 8 karakter olmalı.",
            "PasswordRequiresUpper" => "Şifrede büyük harf olmalı.",
            "PasswordRequiresLower" => "Şifrede küçük harf olmalı.",
            "PasswordRequiresDigit" => "Şifrede rakam olmalı.",
            "PasswordRequiresNonAlphanumeric" => "Şifrede sembol (örn. ! . *) olmalı.",
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta başka bir hesapta kullanılıyor.",
            _ => e.Description
        }));
    }
}
