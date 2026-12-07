using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Models;
using Mps2024.Project.WEB.UI.Services;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class ContactController : Controller
    {
        private readonly IContactFormService _contactFormService;
        private readonly ContactMailSender _mailSender;
        private readonly ILogger<ContactController> _logger;

        public ContactController(IContactFormService contactFormService, ContactMailSender mailSender, ILogger<ContactController> logger)
        {
            _contactFormService = contactFormService;
            _mailSender = mailSender;
            _logger = logger;
        }

        [Route("iletisim")]
        [HttpGet]
        public IActionResult Index()
        {
            return View(new ContactFormViewModel());
        }

        [Route("iletisim")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.ContactForm)]
        public async Task<IActionResult> SendMail(ContactFormViewModel model)
        {
            // Toplama işlemi (captcha) her denemede tek kullanımlıktır
            if (ModelState.IsValid && !Captcha.ValidateCaptchaCode(model.CaptchaCode.Trim(), HttpContext))
            {
                ModelState.AddModelError(nameof(model.CaptchaCode), "Toplama işleminin sonucu yanlış, lütfen tekrar deneyin.");
            }

            if (!ModelState.IsValid)
            {
                model.CaptchaCode = string.Empty;
                return View("Index", model);
            }

            // Türkiye saati ve Türkçe tarih (sunucu ABD'de / İngilizce olabilir)
            var now = StudioClock.Now;
            var tr = new CultureInfo("tr-TR");
            var contactForm = new ContactForm
            {
                NameSurname = model.NameSurname.Trim(),
                Email = model.Email.Trim(),
                Phone = model.Phone.Trim(),
                Message = model.Message.Trim(),
                SendingMailAddress = model.Email.Trim(),
                CaptchaCode = model.CaptchaCode.Trim(),
                KvkkAydinlatmaOkundu = model.AydinlatmaOkundu,
                CreateDate = $"{now.ToString("D", tr)} - {now.ToString("T", tr)}",
                // Ziyaretçinin IP'si (önceden jsonip.com'a soruluyordu; o, sunucunun kendi IP'sini veriyordu)
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty
            };

            int result;
            try
            {
                result = _contactFormService.InsertContactForm(contactForm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "İletişim formu veritabanına kaydedilemedi.");
                result = 0;
            }

            if (result != 1)
            {
                TempData["sonuc"] = "Mesajınız iletilemedi. Lütfen daha sonra tekrar deneyin veya bizi telefonla arayın.";
                return RedirectToAction(nameof(Index));
            }

            // Kayıt veritabanında; e-posta gitmese bile mesaj panelde görünür
            await _mailSender.SendContactNotificationAsync(contactForm);

            TempData["sonuc"] = "Mesajınız alındı, teşekkürler. En kısa sürede size dönüş yapacağız.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult GetCaptchaImage()
        {
            var number1 = Random.Shared.Next(1, 50);
            var number2 = Random.Shared.Next(1, 50);
            var question = new StringBuilder().Append(number1).Append('+').Append(number2).ToString();

            // Resim System.Drawing ile çiziliyor; yalnız Windows sunucuda çalışır (canlı: SmarterASP, Windows)
            if (!OperatingSystem.IsWindows()) return NotFound();
            var result = Captcha.GenerateCaptchaImage(100, 50, question);
            HttpContext.Session.SetString("CaptchaCode", (number1 + number2).ToString());
            return File(result.CaptchaTotalIntData, "image/png");
        }
    }
}
