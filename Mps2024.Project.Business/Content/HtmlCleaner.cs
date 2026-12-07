using AngleSharp.Dom;
using Ganss.Xss;

namespace Mps2024.Project.Business.Content
{
    /// <summary>
    /// Panelde zengin editörle yazılan HTML'i temizler (XSS koruması).
    /// Yalnız aşağıdaki etiketler ve öznitelikler kalır; script, style, olay (onclick vb.), iframe, data: adresleri silinir.
    /// </summary>
    public static class HtmlCleaner
    {
        private static readonly string[] Etiketler =
        {
            "p", "br", "h2", "h3", "h4", "strong", "b", "em", "i", "u", "s",
            "ul", "ol", "li", "a", "img", "blockquote", "hr"
        };

        private static readonly string[] Oznitelikler = { "href", "title", "target", "rel", "src", "alt", "width", "height" };

        private static HtmlSanitizer Olustur()
        {
            var s = new HtmlSanitizer();
            s.AllowedTags.Clear();
            foreach (var t in Etiketler) s.AllowedTags.Add(t);
            s.AllowedAttributes.Clear();
            foreach (var a in Oznitelikler) s.AllowedAttributes.Add(a);
            s.AllowedCssProperties.Clear();
            s.AllowedAtRules.Clear();
            s.AllowedSchemes.Clear();
            foreach (var sc in new[] { "https", "http", "mailto", "tel" }) s.AllowedSchemes.Add(sc);
            s.UriAttributes.Clear();
            s.UriAttributes.Add("href");
            s.UriAttributes.Add("src");

            s.PostProcessNode += (_, e) =>
            {
                if (e.Node is not IElement el) return;
                if (el.LocalName == "a" && el.GetAttribute("target") == "_blank")
                {
                    el.SetAttribute("rel", "noopener");
                }
                if (el.LocalName == "a" && el.GetAttribute("target") is string hedef && hedef != "_blank")
                {
                    el.RemoveAttribute("target");
                }
                // Görseller yalnız sitenin kendi klasöründen ya da https adresinden
                if (el.LocalName == "img")
                {
                    var src = el.GetAttribute("src") ?? "";
                    var uygun = (src.StartsWith("/") && !src.StartsWith("//")) || src.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                    if (!uygun) { el.Remove(); return; } // kaynağı uygun olmayan görsel tümden çıkar
                    if (string.IsNullOrEmpty(el.GetAttribute("alt"))) el.SetAttribute("alt", "");
                }
            };
            return s;
        }

        public static string Clean(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            var temiz = Olustur().Sanitize(html).Trim();
            // Editörün boş bıraktığı içerik ("<p><br></p>") boş sayılır
            var yalin = temiz.Replace("<p>", "").Replace("</p>", "").Replace("<br>", "").Replace("&nbsp;", "").Trim();
            return yalin.Length == 0 ? string.Empty : temiz;
        }
    }
}
