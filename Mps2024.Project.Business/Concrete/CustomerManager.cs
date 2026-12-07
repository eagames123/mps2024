using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class CustomerManager : ICustomerService
    {
        private readonly ICustomerDal _dal;
        private readonly IStudioSettingService _settings;

        public CustomerManager(ICustomerDal dal, IStudioSettingService settings)
        {
            _dal = dal;
            _settings = settings;
        }

        public async Task<List<Customer>> GetAllAsync(bool onlyActive = false, string? search = null)
        {
            var q = _dal.GetAllQeuryable();
            if (onlyActive) q = q.Where(x => x.IsActive);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(x => x.FullName.Contains(s) || x.Phone.Contains(s) || (x.Email != null && x.Email.Contains(s)));
            }
            return await Task.FromResult(q.OrderBy(x => x.FullName).ToList());
        }

        public Customer? GetById(int id) => _dal.GetById(x => x.id == id);

        public async Task<Customer?> GetByAppUserIdAsync(int appUserId)
        {
            return await _dal.GetAsync(x => x.AppUserId == appUserId);
        }

        public OperationResult Add(Customer customer)
        {
            var hata = Validate(customer);
            if (hata != null) return OperationResult.Fail(hata);

            Normalize(customer);
            var now = StudioClock.Now;
            customer.id = 0;
            customer.CreatedAt = now;
            customer.UpdatedAt = null;
            customer.KvkkInformedAt ??= now;

            if (customer.HealthConsentGiven)
            {
                customer.HealthConsentAt ??= now;
                customer.HealthConsentVersion ??= CurrentConsentVersion();
                customer.HealthConsentMethod ??= "Belirtilmedi";
                customer.HealthConsentRevokedAt = null;
            }
            else
            {
                ClearHealthData(customer);
            }

            _dal.Add(customer);
            return OperationResult.Ok("Müşteri kaydedildi.", customer.id);
        }

        public OperationResult Update(Customer customer)
        {
            var existing = _dal.GetById(x => x.id == customer.id);
            if (existing == null) return OperationResult.Fail("Müşteri bulunamadı.");

            var hata = Validate(customer);
            if (hata != null) return OperationResult.Fail(hata);
            Normalize(customer);

            existing.FullName = customer.FullName;
            existing.Phone = customer.Phone;
            existing.Email = customer.Email;
            existing.Address = customer.Address;
            existing.AdminNote = customer.AdminNote;
            existing.KvkkInformedAt = customer.KvkkInformedAt ?? existing.KvkkInformedAt;

            // Sağlık bilgisi yalnızca geçerli rıza varsa yazılır
            if (existing.HealthConsentGiven)
            {
                existing.HeightCm = customer.HeightCm;
                existing.WeightKg = customer.WeightKg;
                existing.HealthNote = customer.HealthNote;
            }

            existing.UpdatedAt = StudioClock.Now;
            _dal.Update(existing);
            return OperationResult.Ok("Müşteri bilgileri güncellendi.", existing.id);
        }

        public OperationResult GiveHealthConsent(int customerId, string method)
        {
            var c = _dal.GetById(x => x.id == customerId);
            if (c == null) return OperationResult.Fail("Müşteri bulunamadı.");

            var now = StudioClock.Now;
            c.HealthConsentGiven = true;
            c.HealthConsentAt = now;
            c.HealthConsentVersion = CurrentConsentVersion();
            c.HealthConsentMethod = string.IsNullOrWhiteSpace(method) ? "Belirtilmedi" : method.Trim();
            c.HealthConsentRevokedAt = null;
            c.KvkkInformedAt ??= now;
            c.UpdatedAt = now;
            _dal.Update(c);
            return OperationResult.Ok("Açık rıza kaydedildi. Sağlık bilgileri artık girilebilir.", c.id);
        }

        public OperationResult RevokeHealthConsent(int customerId)
        {
            var c = _dal.GetById(x => x.id == customerId);
            if (c == null) return OperationResult.Fail("Müşteri bulunamadı.");

            var now = StudioClock.Now;
            c.HealthConsentGiven = false;
            c.HealthConsentRevokedAt = now;
            ClearHealthData(c);
            c.UpdatedAt = now;
            _dal.Update(c);
            return OperationResult.Ok("Açık rıza geri alındı; boy, kilo ve sağlık notu silindi.", c.id);
        }

        public OperationResult SetActive(int customerId, bool isActive)
        {
            var c = _dal.GetById(x => x.id == customerId);
            if (c == null) return OperationResult.Fail("Müşteri bulunamadı.");
            c.IsActive = isActive;
            c.UpdatedAt = StudioClock.Now;
            _dal.Update(c);
            return OperationResult.Ok(isActive ? "Müşteri aktif yapıldı." : "Müşteri pasife alındı.", c.id);
        }

        public OperationResult LinkAppUser(int customerId, int? appUserId)
        {
            var c = _dal.GetById(x => x.id == customerId);
            if (c == null) return OperationResult.Fail("Müşteri bulunamadı.");
            if (appUserId.HasValue && _dal.GetAllQeuryable().Any(x => x.AppUserId == appUserId && x.id != customerId))
            {
                return OperationResult.Fail("Bu giriş hesabı başka bir müşteriye bağlı.");
            }
            c.AppUserId = appUserId;
            c.UpdatedAt = StudioClock.Now;
            _dal.Update(c);
            return OperationResult.Ok("Giriş hesabı güncellendi.", c.id);
        }

        private string CurrentConsentVersion() => _settings.Get(StudioSettingKeys.HealthConsentVersion, "1");

        private static void ClearHealthData(Customer c)
        {
            c.HeightCm = null;
            c.WeightKg = null;
            c.HealthNote = null;
        }

        private static void Normalize(Customer c)
        {
            c.FullName = c.FullName.Trim();
            c.Phone = c.Phone.Trim();
            c.Email = string.IsNullOrWhiteSpace(c.Email) ? null : c.Email.Trim();
            c.Address = string.IsNullOrWhiteSpace(c.Address) ? null : c.Address.Trim();
            c.HealthNote = string.IsNullOrWhiteSpace(c.HealthNote) ? null : c.HealthNote.Trim();
            c.AdminNote = string.IsNullOrWhiteSpace(c.AdminNote) ? null : c.AdminNote.Trim();
        }

        private static string? Validate(Customer c)
        {
            if (string.IsNullOrWhiteSpace(c.FullName)) return "Ad soyad boş olamaz.";
            if (string.IsNullOrWhiteSpace(c.Phone)) return "Telefon boş olamaz.";
            if (c.HeightCm is < 50 or > 250) return "Boy 50 ile 250 cm arasında olmalı.";
            if (c.WeightKg is < 20m or > 300m) return "Kilo 20 ile 300 kg arasında olmalı.";
            return null;
        }
    }
}
