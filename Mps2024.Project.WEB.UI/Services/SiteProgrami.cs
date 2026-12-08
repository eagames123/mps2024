using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.WEB.UI.Services
{
    /// <summary>
    /// Sitedeki ders programının görünürlüğü (kullanıcı kararı, 8 Ara 2026: varsayılan kapalı, elle açılır).
    /// - Ayarlar > SiteScheduleVisible = true: haftalık program görünür (özel dersler hariç).
    /// - Kapalıyken İçerik > Ders programı > "Program kapalıyken yazı" doluysa sayfa yalnız o yazıyla açılır.
    /// - İkisi de yoksa sayfa 404, menü/anasayfa bağlantısı ve sitemap satırı gizlenir.
    /// </summary>
    public static class SiteProgrami
    {
        public static bool ProgramAcik(IStudioSettingService ayarlar) => ayarlar.GetBool(StudioSettingKeys.SiteScheduleVisible, false);

        public static bool BilgiYazisiVar(ISiteContentService icerik) => !string.IsNullOrWhiteSpace(icerik.Metin("program.kapaliYazi"));

        public static bool SayfaVar(IStudioSettingService ayarlar, ISiteContentService icerik) => ProgramAcik(ayarlar) || BilgiYazisiVar(icerik);
    }
}
