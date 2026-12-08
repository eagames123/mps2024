using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Results;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>
    /// Panel ekranları için ortak: yönetici ve eğitmen girer (yalnız yöneticiye açık ekranlar ayrıca
    /// [Authorize(Roles = AppRoles.Admin)] taşır), işlem sonucunu bildirim olarak gösterme, güvenli geri dönüş.
    /// </summary>
    [Authorize(Roles = AppRoles.Panel)]
    [Area("Admin")]
    public abstract class PanelControllerBase : Controller
    {
        protected void Bildir(OperationResult sonuc)
        {
            TempData[sonuc.Success ? "mesaj" : "hata"] = sonuc.Message;
        }

        protected void Hata(string mesaj) => TempData["hata"] = mesaj;

        /// <summary>Eğitmen başkasının kaydını düzenlemeye çalışırsa gösterilen mesaj.</summary>
        protected const string YetkiYok = "Bu işlem için yetkiniz yok: eğitmenler yalnız kendi müşterilerini ve derslerini düzenleyebilir.";

        /// <summary>Formdan gelen dönüş adresi bu siteye aitse oraya, değilse varsayılana döner.</summary>
        protected IActionResult GeriDon(string? returnUrl, string varsayilanAction, string varsayilanController, object? routeValues = null)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction(varsayilanAction, varsayilanController, routeValues);
        }
    }
}
