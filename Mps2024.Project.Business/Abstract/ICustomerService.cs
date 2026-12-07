using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface ICustomerService
    {
        /// <summary>Müşteri listesi; arama ad, telefon veya e-postada yapılır.</summary>
        Task<List<Customer>> GetAllAsync(bool onlyActive = false, string? search = null);
        Customer? GetById(int id);
        Task<Customer?> GetByAppUserIdAsync(int appUserId);

        /// <summary>Yeni müşteri. Sağlık bilgileri yalnızca HealthConsentGiven işaretliyse kaydedilir.</summary>
        OperationResult Add(Customer customer);
        /// <summary>Bilgileri günceller. Rıza alanları buradan değişmez (GiveHealthConsent / RevokeHealthConsent).</summary>
        OperationResult Update(Customer customer);

        /// <summary>Sağlık verileri için açık rıza kaydı. method: "Islak imza", "Müşteri paneli" vb.</summary>
        OperationResult GiveHealthConsent(int customerId, string method);
        /// <summary>Rıza geri alınır; boy, kilo ve sağlık notu silinir.</summary>
        OperationResult RevokeHealthConsent(int customerId);

        OperationResult SetActive(int customerId, bool isActive);
        OperationResult LinkAppUser(int customerId, int? appUserId);
    }
}
