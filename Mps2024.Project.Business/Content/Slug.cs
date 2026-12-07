using System.Text;

namespace Mps2024.Project.Business.Content
{
    /// <summary>Başlıktan adres üretir: "Pilates'e Başlarken: 5 İpucu" → "pilatese-baslarken-5-ipucu".</summary>
    public static class Slug
    {
        public const int MaxLength = 80;

        public static string Create(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var sb = new StringBuilder();
            foreach (var ch in text.Trim())
            {
                var c = ch switch
                {
                    'ç' or 'Ç' => 'c',
                    'ğ' or 'Ğ' => 'g',
                    'ı' or 'I' or 'İ' or 'i' => 'i',
                    'ö' or 'Ö' => 'o',
                    'ş' or 'Ş' => 's',
                    'ü' or 'Ü' => 'u',
                    'â' or 'Â' => 'a',
                    'î' or 'Î' => 'i',
                    'û' or 'Û' => 'u',
                    _ => char.ToLowerInvariant(ch)
                };
                if (c is '\'' or '’') continue; // "Pilates'e" → "pilatese"
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
            }
            var s = sb.ToString().Trim('-');
            if (s.Length > MaxLength) s = s[..MaxLength].TrimEnd('-');
            return s;
        }
    }
}
