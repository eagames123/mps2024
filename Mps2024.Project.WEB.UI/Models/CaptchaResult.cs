namespace Mps2024.Project.WEB.UI.Models
{
    public class CaptchaResult
    {
        public string CaptchaCode { get; set; } = string.Empty;

        /// <summary>PNG resmi</summary>
        public byte[] CaptchaTotalIntData { get; set; } = Array.Empty<byte>();
    }
}
