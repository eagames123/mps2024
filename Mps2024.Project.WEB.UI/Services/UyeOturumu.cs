using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Services
{
    public static class UyeOturumu
    {
        /// <summary>Üye girişi yapmış (Musteri rolündeki) aktif müşteri; yoksa null.</summary>
        public static async Task<Customer?> GetCurrentMemberAsync(this ICustomerService customers, UserManager<AppUser> users, ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true || !user.IsInRole(AppRoles.Customer)) return null;
            if (!int.TryParse(users.GetUserId(user), out var userId)) return null;
            var c = await customers.GetByAppUserIdAsync(userId);
            return c is { IsActive: true } ? c : null;
        }
    }
}
