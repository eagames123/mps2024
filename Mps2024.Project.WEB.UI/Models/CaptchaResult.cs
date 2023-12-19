namespace Mps2024.Project.WEB.UI.Models
{
    public class CaptchaResult
    {
        public string CaptchaCode { get; set; }
        public byte[] CaptchaByteData { get; set; }
        public string CaptchBase64Data => Convert.ToBase64String(CaptchaByteData);
        public DateTime Timestamp { get; set; }

        public int CaptchaTotal { get; set; }
        public byte[] CaptchaTotalIntData { get; set; }
        public string CaptchINTBase64Data => Convert.ToBase64String(CaptchaTotalIntData);
    }
}
