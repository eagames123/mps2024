using System.Globalization;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.WEB.UI.Areas.Admin.Models
{
    /// <summary>Panelde kullanılan Türkçe etiketler ve sayı okuma yardımcıları.</summary>
    public static class Etiket
    {
        public static string Ders(ClassType? t) => t switch
        {
            ClassType.AletliPilates => "Aletli Pilates",
            ClassType.MatPilates => "Mat Pilates",
            ClassType.GrupPilates => "Grup Pilates",
            ClassType.FonksiyonelEgzersiz => "Fonksiyonel Egzersiz",
            ClassType.KisiselAntrenman => "Kişisel Antrenman",
            null => "Tüm dersler",
            _ => t.ToString() ?? ""
        };

        public static string Durum(ReservationStatus s) => s switch
        {
            ReservationStatus.Reserved => "Kayıtlı",
            ReservationStatus.Attended => "Geldi",
            ReservationStatus.NoShow => "Gelmedi",
            ReservationStatus.Cancelled => "İptal",
            _ => s.ToString()
        };

        public static string DurumRenk(ReservationStatus s) => s switch
        {
            ReservationStatus.Reserved => "info",
            ReservationStatus.Attended => "success",
            ReservationStatus.NoShow => "warning",
            ReservationStatus.Cancelled => "secondary",
            _ => "light"
        };

        public static readonly ClassType[] DersTurleri = Enum.GetValues<ClassType>();

        public static readonly string[] RizaYontemleri = { "Islak imza", "E-posta ile onay", "Müşteri paneli" };

        private static readonly CultureInfo Tr = new("tr-TR");
        public static string Gun(DateTime d) => d.ToString("dd MMMM dddd", Tr);
        public static string Tarih(DateTime d) => d.ToString("dd.MM.yyyy", Tr);
        public static string TarihSaat(DateTime d) => d.ToString("dd.MM.yyyy HH:mm", Tr);
        public static string Para(decimal? v) => v.HasValue ? v.Value.ToString("N2", Tr) + " ₺" : "-";
    }

    public static class FormParse
    {
        /// <summary>"62,5" veya "62.5" gibi yazılan ondalıklı sayıyı okur (sunucu dili ne olursa olsun). Boşsa null.</summary>
        public static bool TryDecimal(string? text, out decimal? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text)) return true;
            var t = text.Trim().Replace(" ", "").Replace("₺", "");
            // Hem nokta hem virgül varsa sondaki ondalık ayırıcıdır (1.250,50 veya 1,250.50)
            var lastComma = t.LastIndexOf(',');
            var lastDot = t.LastIndexOf('.');
            if (lastComma >= 0 && lastDot >= 0)
            {
                t = lastComma > lastDot ? t.Replace(".", "").Replace(',', '.') : t.Replace(",", "");
            }
            else
            {
                t = t.Replace(',', '.');
            }
            if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
            {
                value = d;
                return true;
            }
            return false;
        }

        public static string Yaz(decimal? v) => v.HasValue ? v.Value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') : "";
    }
}
