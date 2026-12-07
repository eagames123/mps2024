using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Services.Bildirim;

namespace Mps2024.Project.WEB.UI.Controllers
{
    /// <summary>
    /// Telefon bildirimi aboneliği (giriş yapmış müşteri ya da yönetici). JSON; CSRF başlığı (RequestVerificationToken) zorunlu.
    /// Tarayıcı tarafı: wwwroot/js/bildirim.js
    /// </summary>
    [Authorize]
    public class BildirimController : Controller
    {
        private readonly INotificationService _servis;
        private readonly UserManager<AppUser> _users;

        public BildirimController(INotificationService servis, UserManager<AppUser> users)
        {
            _servis = servis;
            _users = users;
        }

        public record AbonelikAnahtarlari(string? P256dh, string? Auth);
        public record AbonelikIstegi(string? Endpoint, AbonelikAnahtarlari? Keys);

        [HttpPost("bildirim/abone")]
        [ValidateAntiForgeryToken]
        public IActionResult Abone([FromBody] AbonelikIstegi istek)
        {
            if (!int.TryParse(_users.GetUserId(User), out var kullanici)) return Unauthorized();
            var sonuc = _servis.Subscribe(kullanici, istek?.Endpoint ?? "", istek?.Keys?.P256dh ?? "", istek?.Keys?.Auth ?? "",
                Request.Headers.UserAgent.ToString());
            return sonuc.Success ? Json(new { mesaj = sonuc.Message }) : BadRequest(new { hata = sonuc.Message });
        }

        [HttpPost("bildirim/iptal")]
        [ValidateAntiForgeryToken]
        public IActionResult Iptal([FromBody] AbonelikIstegi istek)
        {
            if (!int.TryParse(_users.GetUserId(User), out var kullanici)) return Unauthorized();
            if (!string.IsNullOrWhiteSpace(istek?.Endpoint)) _servis.Unsubscribe(kullanici, istek.Endpoint);
            return Json(new { mesaj = "Bu cihazda bildirimler kapatıldı." });
        }

        [HttpPost("bildirim/deneme")]
        [ValidateAntiForgeryToken]
        public IActionResult Deneme([FromServices] Bildirimci bildirimci)
        {
            if (!int.TryParse(_users.GetUserId(User), out var kullanici)) return Unauthorized();
            if (_servis.CountSubscriptions(kullanici) == 0) return BadRequest(new { hata = "Bu hesapta bildirim açılmış cihaz yok." });
            bildirimci.DenemePush(kullanici);
            return Json(new { mesaj = "Deneme bildirimi gönderildi; birkaç saniye içinde gelir." });
        }
    }
}
