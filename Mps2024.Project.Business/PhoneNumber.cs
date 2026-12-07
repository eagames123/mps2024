namespace Mps2024.Project.Business
{
    /// <summary>
    /// Türkiye telefon numarası: tek biçimde saklanır (0 + 10 rakam, örn. 05551234567).
    /// "+90 555 123 45 67", "0555-123-4567", "5551234567" hepsi aynı numaraya çevrilir; böylece
    /// aynı kişi iki kez kaydedilmez ve üye girişinde telefonla bulunur.
    /// </summary>
    public static class PhoneNumber
    {
        /// <returns>Geçerliyse "05551234567" biçimi, değilse null.</returns>
        public static string? Normalize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var d = new string(input.Where(char.IsDigit).ToArray());
            if (d.StartsWith("0090")) d = d[4..];
            else if (d.StartsWith("90") && d.Length == 12) d = d[2..];
            if (d.Length == 10 && d[0] != '0') d = "0" + d;
            if (d.Length != 11 || d[0] != '0' || d[1] == '0') return null;
            return d;
        }

        /// <summary>Gösterim: "0555 123 45 67".</summary>
        public static string Format(string? phone)
        {
            var n = Normalize(phone);
            if (n == null) return phone ?? string.Empty;
            return $"{n[..4]} {n[4..7]} {n[7..9]} {n[9..]}";
        }
    }
}
