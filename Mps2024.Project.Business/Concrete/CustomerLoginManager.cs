using System.Security.Cryptography;
using System.Text;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class CustomerLoginManager : ICustomerLoginService
    {
        private const int CodeValidMinutes = 10;
        private const int MaxAttempts = 5;
        private const int ResendWaitSeconds = 60;
        private const int MaxCodesPerHour = 5;

        private readonly ILoginCodeDal _codeDal;
        private readonly ICustomerDal _customerDal;

        public CustomerLoginManager(ILoginCodeDal codeDal, ICustomerDal customerDal)
        {
            _codeDal = codeDal;
            _customerDal = customerDal;
        }

        public LoginCodeRequest RequestCode(string identifier, string? ip)
        {
            var customer = FindCustomer(identifier);
            if (customer == null || !customer.IsActive || string.IsNullOrWhiteSpace(customer.Email))
            {
                // Kayıtlı olmayan için de aynı ekran açılır; bu anahtarla hiçbir kod doğrulanmaz
                return new LoginCodeRequest { Token = NewToken() };
            }

            var now = StudioClock.Now;
            var recent = _codeDal.GetAllQeuryable()
                .Where(x => x.CustomerId == customer.id && x.CreatedAt > now.AddHours(-1))
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            // Çok sık istek: yeni kod üretme, son geçerli kodun ekranına yönlendir
            var last = recent.FirstOrDefault();
            if (last != null && last.UsedAt == null && last.ExpiresAt > now
                && (last.CreatedAt > now.AddSeconds(-ResendWaitSeconds) || recent.Count >= MaxCodesPerHour))
            {
                return new LoginCodeRequest { Token = last.Token };
            }
            if (recent.Count >= MaxCodesPerHour)
            {
                return new LoginCodeRequest { Token = NewToken() };
            }

            var token = NewToken();
            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            _codeDal.Add(new LoginCode
            {
                CustomerId = customer.id,
                Token = token,
                CodeHash = Hash(token, code),
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(CodeValidMinutes),
                RequestIp = ip
            });
            return new LoginCodeRequest { Token = token, Customer = customer, Code = code };
        }

        public LoginCodeVerification VerifyCode(string token, string code)
        {
            const string genel = "Kod hatalı veya süresi dolmuş. Yeni kod isteyebilirsiniz.";
            code = new string((code ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(token) || code.Length != 6) return new LoginCodeVerification { Error = "6 haneli kodu yazın." };

            var lc = _codeDal.GetById(x => x.Token == token);
            var now = StudioClock.Now;
            if (lc == null || lc.UsedAt != null || lc.ExpiresAt <= now) return new LoginCodeVerification { Error = genel };
            if (lc.FailedAttempts >= MaxAttempts)
                return new LoginCodeVerification { Error = "Çok fazla hatalı deneme yapıldı. Yeni kod isteyin." };

            var expected = Convert.FromHexString(lc.CodeHash);
            var actual = Convert.FromHexString(Hash(token, code));
            if (!CryptographicOperations.FixedTimeEquals(expected, actual))
            {
                lc.FailedAttempts++;
                _codeDal.Update(lc);
                var kalan = MaxAttempts - lc.FailedAttempts;
                return new LoginCodeVerification { Error = kalan > 0 ? $"Kod hatalı. {kalan} deneme hakkınız kaldı." : "Çok fazla hatalı deneme yapıldı. Yeni kod isteyin." };
            }

            lc.UsedAt = now;
            _codeDal.Update(lc);

            var customer = _customerDal.GetAllQeuryable().FirstOrDefault(x => x.id == lc.CustomerId);
            if (customer == null || !customer.IsActive) return new LoginCodeVerification { Error = "Hesabınız aktif değil. Lütfen stüdyoyla iletişime geçin." };
            return new LoginCodeVerification { Customer = customer };
        }

        /// <summary>Telefon (her biçimde) veya e-posta ile müşteriyi bulur.</summary>
        private Customer? FindCustomer(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier)) return null;
            var id = identifier.Trim();
            if (id.Contains('@'))
            {
                var email = id.ToLowerInvariant();
                return _customerDal.GetAllQeuryable().FirstOrDefault(x => x.Email == email);
            }
            var phone = PhoneNumber.Normalize(id);
            return phone == null ? null : _customerDal.GetAllQeuryable().FirstOrDefault(x => x.Phone == phone);
        }

        private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));

        private static string Hash(string token, string code) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token + ":" + code)));
    }
}
