namespace Mps2024.Project.WEB.UI.Data
{
    /// <summary>
    /// Uygulamadaki rol adları. Rol adını her yerde elle yazmamak için tek yerde tutulur.
    /// </summary>
    public static class AppRoles
    {
        public const string Admin = "Admin";
        /// <summary>Stüdyo müşterisi (sitedeki "Üye girişi" ile kodla girer).</summary>
        public const string Customer = "Musteri";
        /// <summary>Eğitmen: panele girer; tüm müşteri ve dersleri görür, yalnız kendi müşterilerini ve derslerini düzenler. Site içeriğine giremez.</summary>
        public const string Instructor = "Egitmen";
        /// <summary>Panele girebilen roller (Authorize için virgüllü).</summary>
        public const string Panel = Admin + "," + Instructor;
    }
}
