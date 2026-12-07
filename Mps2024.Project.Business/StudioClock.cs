namespace Mps2024.Project.Business
{
    /// <summary>
    /// Stüdyo saati (Türkiye). Canlı sunucu ABD'de olduğundan DateTime.Now kullanılmaz.
    /// Türkiye 2016'dan beri yaz/kış saati uygulamıyor: her zaman UTC+3.
    /// </summary>
    public static class StudioClock
    {
        public static DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(3), DateTimeKind.Unspecified);
        public static DateTime Today => Now.Date;
    }
}
