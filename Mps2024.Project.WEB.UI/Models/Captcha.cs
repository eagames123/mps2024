using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace Mps2024.Project.WEB.UI.Models
{
    public static class Captcha
    {

        public static string GenerateCaptchaCode()
        {
            Random rnd = new Random();
            byte sayi1 = (byte)rnd.Next(1, 9);
            byte sayi2 = (byte)rnd.Next(1, 9);
            StringBuilder sb1 = new StringBuilder();
            sb1.Append(sayi1.ToString());
            sb1.Append("+");
            sb1.Append(sayi2.ToString());
            return sb1.ToString();
        }

        public static bool ValidateCaptchaCode(string userInputCaptcha, HttpContext context)
        {
            var isValid = userInputCaptcha == context.Session.GetString("CaptchaCode");
            context.Session.Remove("CaptchaCode");
            return isValid;
        }

        public static CaptchaResult GenerateCaptchaImage(int width, int height, string captchaCode)
        {
            using (Bitmap baseMap = new Bitmap(width, height))
            using (Graphics graph = Graphics.FromImage(baseMap))
            {
                Random rand = new Random();
                graph.Clear(GetRandomLightColor());
                DrawCaptchaCode();
                MemoryStream ms = new MemoryStream();
                baseMap.Save(ms, ImageFormat.Png);
                return new CaptchaResult { CaptchaCode = captchaCode, CaptchaTotalIntData = ms.ToArray(), Timestamp = DateTime.Now };
                int GetFontSize(int imageWidth, int captchCodeCount)
                {
                    var averageSize = imageWidth / captchCodeCount;
                    return Convert.ToInt32(averageSize);
                }
                Color GetRandomDeepColor()
                {
                    int redlow = 160, greenLow = 100, blueLow = 160;
                    return Color.FromArgb(rand.Next(redlow), rand.Next(greenLow), rand.Next(blueLow));
                }
                Color GetRandomLightColor()
                {
                    int low = 180, high = 255;
                    int nRend = rand.Next(high) % (high - low) + low;
                    int nGreen = rand.Next(high) % (high - low) + low;
                    int nBlue = rand.Next(high) % (high - low) + low;
                    return Color.FromArgb(nRend, nGreen, nBlue);
                }

                void DrawCaptchaCode()
                {
                    SolidBrush fontBrush = new SolidBrush(Color.Black);
                    int fontSize = GetFontSize(width, captchaCode.Length);
                    Font font = new Font(FontFamily.GenericSerif, fontSize, FontStyle.Italic, GraphicsUnit.World);
                    for (int i = 0; i < captchaCode.Length; i++)
                    {
                        fontBrush.Color = GetRandomDeepColor();

                        int shiftPx = fontSize / 6;

                        float x = i * fontSize + rand.Next(-shiftPx, shiftPx) + rand.Next(-shiftPx, shiftPx);
                        int maxY = height - fontSize;
                        if (maxY < 0) maxY = 0;
                        float y = rand.Next(0, maxY);

                        graph.DrawString(captchaCode[i].ToString(), font, fontBrush, x, y);
                    }
                }
            }
        }

    }
}
