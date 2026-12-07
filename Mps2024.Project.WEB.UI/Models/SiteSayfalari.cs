namespace Mps2024.Project.WEB.UI.Models
{
    /// <summary>
    /// Sitedeki ders ve eğitmen sayfaları: içerik anahtarı (SiteContentCatalog'da ders.{Id}.* / egitmen.{Id}.*) ve sayfanın action adı.
    /// Adresler (route) değişmedi: /aletli-pilates, /serkan-salihoglu ...
    /// </summary>
    public static class SiteSayfalari
    {
        public static readonly (string Id, string Action)[] Dersler =
        {
            ("aletli", "AletliPilates"),
            ("mat", "MatPilates"),
            ("grup", "GrupPilates"),
            ("fonksiyonel", "FonksiyonelEgzersiz"),
            ("kisisel", "KisiselAntrenman")
        };

        /// <summary>Anasayfada gösterilen üç ders.</summary>
        public static readonly string[] AnasayfaDersleri = { "aletli", "mat", "fonksiyonel" };

        public static readonly (string Id, string Action)[] Egitmenler =
        {
            ("serkan", "SerkanSalihoglu"),
            ("elif", "Elifsalihoglu")
        };

        public static string DersAction(string id) => Dersler.First(d => d.Id == id).Action;
    }

    public record DersKartiModel(string Id, bool BaslikH2 = false, bool Lazy = true);
}
