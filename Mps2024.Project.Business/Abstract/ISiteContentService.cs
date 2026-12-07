using Mps2024.Project.Business.Content;
using Mps2024.Project.Business.Results;

namespace Mps2024.Project.Business.Abstract
{
    public interface ISiteContentService
    {
        /// <summary>Panelde girilen değer; girilmemişse SiteContentCatalog'daki varsayılan. Hiçbir zaman null değil.</summary>
        string Metin(string key);

        /// <summary>Zengin editör alanı (kayıtta temizlenmiş HTML). Görünümde Html.Raw ile basılır.</summary>
        string Html(string key);

        /// <summary>Arama bağlantısı: "tel:02163259700".</summary>
        string TelefonHref();

        /// <summary>Bir grubun panelde kayıtlı değerleri (varsayılanda kalanlar yer almaz).</summary>
        IReadOnlyDictionary<string, string> GetSaved(ContentGroup group);

        /// <summary>Grubun alanlarını kaydeder. Boş bırakılan ya da varsayılanla aynı olan alan varsayılana döner.</summary>
        OperationResult SaveGroup(string groupId, IDictionary<string, string?> values);
    }
}
