using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net.Mail;
using System.Net;
using System.Text;
using Microsoft.Security.Application;
using Mps2024.Project.WEB.UI.Models;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Business.Abstract;

namespace Mps2024.Project.WEB.UI.Controllers
{
    public class ContactController : Controller
    {

        private readonly IContactFormService _contactFormService;

        public ContactController(IContactFormService contactFormService)
        {
            _contactFormService = contactFormService;
        }

        [Route("iletisim")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult SendMail(ContactForm contactForm, string gelenSonuc, string defaultSonuc)
        {
            if (string.IsNullOrEmpty(contactForm.NameSurname) || string.IsNullOrEmpty(contactForm.Email) || string.IsNullOrEmpty(contactForm.Phone) || string.IsNullOrEmpty(contactForm.Message))
            {
                TempData["sonuc"] = "Lütfen tüm alanları doldurun";
                return RedirectToAction("Index", "Contact");
            }
            else
            {
                if (Captcha.ValidateCaptchaCode(contactForm.CaptchaCode, HttpContext))
                {
                    contactForm.NameSurname = Sanitizer.GetSafeHtmlFragment(contactForm.NameSurname);
                    contactForm.Email = Sanitizer.GetSafeHtmlFragment(contactForm.Email);
                    contactForm.Phone = Sanitizer.GetSafeHtmlFragment(contactForm.Phone);
                    contactForm.Message = Sanitizer.GetSafeHtmlFragment(contactForm.Message);
                    ContactForm contactForms = new ContactForm();
                    contactForms.Email = contactForm.Email;
                    contactForms.NameSurname = contactForm.NameSurname;
                    contactForms.Phone = contactForm.Phone;
                    contactForms.Message = contactForm.Message;
                    contactForms.CreateDate = $"{DateTime.Now.ToLongDateString()} - {DateTime.Now.ToLongTimeString()}";
                    contactForms.CaptchaCode = contactForm.CaptchaCode;
                    contactForms.SendingMailAddress = contactForms.Email;
                    //IpAdres Alma
                    var client1 = new HttpClient();
                    string resultIP = client1.GetStringAsync("https://jsonip.com/").Result;
                    RemoteIp remoteIpDto = JsonConvert.DeserializeObject<RemoteIp>(resultIP);
                    var adres = remoteIpDto.IP;
                    //IpAdres Alma
                    contactForms.IpAddress = adres;
                    int result = _contactFormService.InsertContactForm(contactForms);
                    if (result == 1)
                    {
                        //SmtpClient client = new SmtpClient("smtp.gmail.com", 587);
                        SmtpClient client = new SmtpClient("webmail.marvelpilatesstudio.com", 587);
                        MailMessage mesaj = new MailMessage();
                        mesaj.To.Add($"{contactForms.Email}");
                        mesaj.Bcc.Add("iletisim@marvelpilatesstudio.com,serkan.salihoglu@hotmail.com,salihogluserkan84@gmail.com,erkan.salihoglu@hotmail.com");
                        mesaj.From = new MailAddress("iletisim@marvelpilatesstudio.com");
                        mesaj.Subject = "İletişim Formu";
                        mesaj.Body = "Ad Soyad : " + contactForms.NameSurname + "<br/> E-Posta Adres : " + contactForms.Email + "<br/> Telefon Numarası : " + contactForms.Phone + "<br/> Mesaj : " + contactForms.Message;

                        /* Spama Düşmeyi engelliyor */
                        AlternateView plainView = AlternateView.CreateAlternateViewFromString(System.Text.RegularExpressions.Regex.Replace(mesaj.Body, @"<(.|\n)*?>", string.Empty), null, "text/plain");
                        AlternateView htmlView = AlternateView.CreateAlternateViewFromString(mesaj.Body, null, "text/html");
                        mesaj.AlternateViews.Add(plainView);
                        mesaj.AlternateViews.Add(htmlView);

                        NetworkCredential guvenlik = new NetworkCredential("iletisim@marvelpilatesstudio.com", "6hK5npFnGuexDmB");
                        client.Credentials = guvenlik;
                        client.EnableSsl = true; // gmail olduğunda true yapıyoruz
                        client.EnableSsl = false;
                        client.Send(mesaj);
                        //TempData["sonuc"] = "Mesajınız Gönderildi, Teşekkürler. Mailin bir kopyası mail adresinize iletildi.";
                        TempData["sonuc"] = "Mesajınız Gönderildi, Teşekkürler.";
                    }
                    else
                    {
                        TempData["sonuc"] = "Mesajınız İletilmedi.";
                    }
                    return RedirectToAction("Index", "Contact");
                }
                else
                {

                    TempData["sonuc"] = "Lütfen Toplama İşlemini Kontrol Edin";
                    return RedirectToAction("Index", "Contact");
                }
            }
        }

        public IActionResult GetCaptchaImage()
        {
            //Random Sayısal İşlem yapılabilir. Topla-Çıkar-Çarpma-Bölme
            Random rnd = new Random();
            byte sayi1 = (byte)rnd.Next(1, 99);
            byte sayi2 = (byte)rnd.Next(1, 99);
            StringBuilder sb1 = new StringBuilder();
            sb1.Append(sayi1.ToString());
            sb1.Append("+");
            sb1.Append(sayi2.ToString());
            int sonuc = sayi1 + sayi2;
            int width = 100;
            int height = 50;
            var captchaCode = Captcha.GenerateCaptchaCode();
            var result = Captcha.GenerateCaptchaImage(width, height, sb1.ToString());
            HttpContext.Session.SetString("CaptchaCode", sonuc.ToString());
            Stream s = new MemoryStream(result.CaptchaTotalIntData);
            return new FileStreamResult(s, "image/png");
        }

    }
}
