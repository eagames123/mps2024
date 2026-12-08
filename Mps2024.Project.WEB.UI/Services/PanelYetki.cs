using System.Security.Claims;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Data;

namespace Mps2024.Project.WEB.UI.Services
{
    /// <summary>
    /// Paneldeki kullanıcının yetkisi (istek başına bir kez hesaplanır).
    /// Yönetici her şeyi düzenler. Eğitmen her müşteriyi ve dersi GÖRÜR ama yalnız:
    /// - sorumlu eğitmeni kendisi olan müşterileri (Customer.InstructorId),
    /// - eğitmeni kendisi olan dersleri (ClassSession.InstructorId)
    /// düzenler. Site içeriği, paket türleri, eğitmenler, ayarlar ve iletişim formları yalnız yöneticiye açık
    /// (controller'larda [Authorize(Roles = AppRoles.Admin)]).
    /// </summary>
    public class PanelYetki
    {
        private readonly ClaimsPrincipal _user;
        private readonly IInstructorService _instructors;
        private bool _yuklendi;
        private Instructor? _egitmen;

        public PanelYetki(IHttpContextAccessor http, IInstructorService instructors)
        {
            _user = http.HttpContext?.User ?? new ClaimsPrincipal();
            _instructors = instructors;
        }

        public bool Yonetici => _user.IsInRole(AppRoles.Admin);
        public bool EgitmenRolu => !Yonetici && _user.IsInRole(AppRoles.Instructor);

        /// <summary>Giriş yapan eğitmenin kaydı (yönetici ya da bağlı eğitmen kaydı yoksa null).</summary>
        public Instructor? Egitmen
        {
            get
            {
                if (_yuklendi) return _egitmen;
                _yuklendi = true;
                if (EgitmenRolu && int.TryParse(_user.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                    _egitmen = _instructors.GetByAppUserId(id);
                return _egitmen;
            }
        }

        public int? EgitmenId => Egitmen?.id;

        private bool Benim(int? instructorId) => instructorId.HasValue && EgitmenId.HasValue && instructorId == EgitmenId;

        public bool MusteriDuzenler(Customer c) => MusteriDuzenler(c.InstructorId);
        public bool MusteriDuzenler(int? musteriEgitmenId) => Yonetici || Benim(musteriEgitmenId);

        public bool DersDuzenler(ClassSession s) => DersDuzenler(s.InstructorId);
        public bool DersDuzenler(int? dersEgitmenId) => Yonetici || Benim(dersEgitmenId);

        /// <summary>Derse kayıt / yoklama / iptal / taşıma: ders ya da müşteri eğitmenin ise yapılabilir.</summary>
        public bool KayitDuzenler(int? dersEgitmenId, int? musteriEgitmenId) => Yonetici || Benim(dersEgitmenId) || Benim(musteriEgitmenId);

        /// <summary>Yeni ders ekleyebilir mi (eğitmen kaydı bağlı olan eğitmen yalnız kendi adına).</summary>
        public bool DersEkler => Yonetici || EgitmenId.HasValue;
    }
}
