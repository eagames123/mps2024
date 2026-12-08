using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>Panelden değiştirilebilen stüdyo ayarları (anahtar/değer). Anahtarlar: StudioSettingKeys.</summary>
    public class StudioSetting : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public static class StudioSettingKeys
    {
        /// <summary>Yeni ders seansı için varsayılan kişi sayısı.</summary>
        public const string DefaultCapacity = "DefaultCapacity";
        /// <summary>Yeni ders seansı için varsayılan süre (dakika).</summary>
        public const string DefaultDurationMinutes = "DefaultDurationMinutes";
        /// <summary>Müşteri panelden kendisi rezervasyon yapabilir mi? (true/false)</summary>
        public const string CustomerSelfBooking = "CustomerSelfBooking";
        /// <summary>Müşteri panelden kendisi iptal edebilir mi? (true/false)</summary>
        public const string CustomerSelfCancel = "CustomerSelfCancel";
        /// <summary>Geçerli açık rıza metni sürümü.</summary>
        public const string HealthConsentVersion = "HealthConsentVersion";
        /// <summary>Sitede ders programı (haftalık dersler) gösterilsin mi? Varsayılan hayır.</summary>
        public const string SiteScheduleVisible = "SiteScheduleVisible";
        /// <summary>Paketinde bu kadar (ve daha az) ders kalınca müşteriye "paket yenileme" bildirimi.</summary>
        public const string PackageWarnRemaining = "PackageWarnRemaining";
        /// <summary>Dersten kaç saat önce hatırlatma gönderilsin (0 = gönderilmesin).</summary>
        public const string ReminderHoursBefore = "ReminderHoursBefore";

        // --- Veri sorumlusu / stüdyo kimliği (KVKK metinlerinde ve sitede gösterilir; panelden düzenlenir) ---
        public const string LegalTitle = "LegalTitle";
        public const string LegalTaxInfo = "LegalTaxInfo";
        public const string LegalAddress = "LegalAddress";
        public const string LegalPhone = "LegalPhone";
        public const string LegalEmail = "LegalEmail";
    }
}
