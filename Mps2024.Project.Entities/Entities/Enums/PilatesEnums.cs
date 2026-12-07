namespace Mps2024.Project.Entities.Entities.Enums
{
    /// <summary>Ders türleri (sitedeki hizmetlerle aynı). Veritabanında sayı olarak tutulur.</summary>
    public enum ClassType
    {
        AletliPilates = 1,
        MatPilates = 2,
        GrupPilates = 3,
        FonksiyonelEgzersiz = 4,
        KisiselAntrenman = 5
    }

    /// <summary>Rezervasyon durumu.</summary>
    public enum ReservationStatus
    {
        /// <summary>Yer ayrıldı, ders henüz yapılmadı.</summary>
        Reserved = 1,
        /// <summary>Müşteri derse geldi.</summary>
        Attended = 2,
        /// <summary>Müşteri haber vermeden gelmedi.</summary>
        NoShow = 3,
        /// <summary>İptal edildi. Paketten düşüp düşmeyeceğine yönetici karar verir (DeductsLesson).</summary>
        Cancelled = 4
    }
}
