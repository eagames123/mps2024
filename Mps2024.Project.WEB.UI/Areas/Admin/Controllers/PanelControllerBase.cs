using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mps2024.Project.Business.Results;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Controllers
{
    /// <summary>Panel ekranları için ortak: yalnız yönetici, işlem sonucunu bildirim olarak gösterme, güvenli geri dönüş.</summary>
    [Authorize(Roles = AppRoles.Admin)]
    [Area("Admin")]
    public abstract class PanelControllerBase : Controller
    {
        protected void Bildir(OperationResult sonuc)
        {
            TempData[sonuc.Success ? "mesaj" : "hata"] = sonuc.Message;
        }

        protected void Hata(string mesaj) => TempData["hata"] = mesaj;

        /// <summary>Formdan gelen dönüş adresi bu siteye aitse oraya, değilse varsayılana döner.</summary>
        protected IActionResult GeriDon(string? returnUrl, string varsayilanAction, string varsayilanController, object? routeValues = null)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction(varsayilanAction, varsayilanController, routeValues);
        }
    }
}
