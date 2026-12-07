using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.WEB.UI.Areas.Admin.Models;
using Mps2024.Project.WEB.UI.Data;
using Mps2024.Project.WEB.UI.Models;

namespace Mps2024.Project.WEB.UI.Services.Bildirim
{
    /// <summary>
    /// Bildirim metinlerini hazırlar ve kuyruğa ekler. Kararlar (kullanıcı, 7 Ara 2026):
    /// müşteriye kayıt onayı, stüdyo ders iptali, hatırlatma (önceki akşam 20:00 + 2 saat önce), paket bitiyor;
    /// yöneticiye müşteri siteden ders ayırtınca. Kanallar: e-posta (müşteri kapatabilir) + telefon (izin verdiyse).
    /// </summary>
    public class Bildirimci
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly BildirimKuyrugu _kuyruk;
        private readonly INotificationService _bildirim;
        private readonly ISiteContentService _icerik;
        private readonly UserManager<AppUser> _users;
        private readonly IPackageService _paketler;
        private readonly SmtpSettings _smtp;

        public Bildirimci(BildirimKuyrugu kuyruk, INotificationService bildirim, ISiteContentService icerik,
            UserManager<AppUser> users, IPackageService paketler, IOptions<SmtpSettings> smtp)
        {
            _paketler = paketler;
            _kuyruk = kuyruk;
            _bildirim = bildirim;
            _icerik = icerik;
            _users = users;
            _smtp = smtp.Value;
        }

        /// <summary>Ders kaydı yapıldı (müşteri siteden ya da yönetici panelden).</summary>
        public async Task KayitYapildiAsync(int reservationId, bool musteriYapti)
        {
            var t = _bildirim.GetReservation(reservationId);
            if (t == null) return;
            int? kalanDers = t.DeductsLesson && t.CustomerPackageId.HasValue
                ? _paketler.GetCustomerPackage(t.CustomerPackageId.Value)?.RemainingLessons
                : null;

            var metin = $"{DersBilgisi(t)} dersiniz ayrıldı.";
            if (kalanDers.HasValue) metin += $" Paketinizde kalan ders: {kalanDers.Value}.";
            Musteriye(t, new BildirimMesaji("Dersiniz ayrıldı", metin, "/hesabim", $"kayit-{t.ReservationId}"));

            if (musteriYapti) await YoneticiyeAsync(new BildirimMesaji(
                "Yeni ders kaydı",
                $"{t.FullName} siteden ders ayırttı: {DersBilgisi(t)}.",
                $"/panel/ders-takvimi?tarih={t.StartTime:yyyy-MM-dd}",
                $"yonetici-kayit-{t.ReservationId}"));
        }

        /// <summary>Stüdyo dersi iptal etti. hedefler: iptalden ÖNCE alınmış aktif kayıtlar.</summary>
        public void DersIptalEdildi(IEnumerable<NotificationTarget> hedefler)
        {
            foreach (var t in hedefler)
            {
                if (t.StartTime <= Business.StudioClock.Now) continue; // geçmiş ders için haber verilmez
                Musteriye(t, new BildirimMesaji(
                    "Dersiniz iptal edildi",
                    $"{DersBilgisi(t)} dersi stüdyo tarafından iptal edildi. Paketinizden ders düşmedi. Yeni ders için ders programına bakabilir ya da bizi arayabilirsiniz: {_icerik.Metin("iletisim.telefon")}.",
                    "/ders-programi",
                    $"iptal-{t.ReservationId}"));
            }
        }

        public void AksamHatirlatmasi(NotificationTarget t) => Musteriye(t, new BildirimMesaji(
            "Yarın dersiniz var",
            $"Hatırlatma: yarın {Saat(t.StartTime)} {Etiket.Ders(t.ClassType)} dersiniz var{Egitmen(t)}. Görüşmek üzere!",
            "/hesabim",
            $"hatirlatma-{t.ReservationId}"));

        public void IkiSaatHatirlatmasi(NotificationTarget t) => Musteriye(t, new BildirimMesaji(
            "Dersiniz yaklaşıyor",
            $"Bugün {Saat(t.StartTime)} {Etiket.Ders(t.ClassType)} dersiniz var{Egitmen(t)}. Görüşmek üzere!",
            "/hesabim",
            $"hatirlatma-{t.ReservationId}"));

        /// <summary>Paket bitiyor / ders kalmadı. kalan: kalan ders; bitis: son gün.</summary>
        public void PaketBitiyor(Customer c, string paketAdi, int kalan, DateTime bitis, bool dersAzaldi)
        {
            string baslik, metin;
            if (dersAzaldi && kalan == 0)
            {
                baslik = "Paketinizde ders kalmadı";
                metin = $"\"{paketAdi}\" paketinizdeki tüm dersleri kullandınız.";
            }
            else if (dersAzaldi)
            {
                baslik = $"Paketinizde {kalan} ders kaldı";
                metin = $"\"{paketAdi}\" paketinizde {kalan} ders kaldı (son gün {bitis.ToString("d MMMM", Tr)}).";
            }
            else
            {
                baslik = "Paketiniz bitiyor";
                metin = $"\"{paketAdi}\" paketiniz {bitis.ToString("d MMMM dddd", Tr)} günü bitiyor; kalan ders: {kalan}.";
            }
            metin += $" Yeni paket için bizi arayın: {_icerik.Metin("iletisim.telefon")}.";

            var mesaj = new BildirimMesaji(baslik, metin, "/hesabim", $"paket-{c.id}");
            _kuyruk.Ekle(new BildirimIsi(mesaj,
                c.AppUserId.HasValue ? new[] { c.AppUserId.Value } : Array.Empty<int>(),
                c.EmailNotifications && !string.IsNullOrWhiteSpace(c.Email) ? new[] { new EpostaAlici(c.Email!, c.FullName) } : Array.Empty<EpostaAlici>()));
        }

        /// <summary>Hesabım / panel "Deneme bildirimi gönder" düğmesi.</summary>
        public void DenemePush(int appUserId) => _kuyruk.Ekle(new BildirimIsi(
            new BildirimMesaji("Bildirimler açık", "Marvel Pilates bildirimleri bu cihaza gelecek.", "/", "deneme"),
            new[] { appUserId }, Array.Empty<EpostaAlici>()));

        private void Musteriye(NotificationTarget t, BildirimMesaji mesaj)
        {
            _kuyruk.Ekle(new BildirimIsi(mesaj,
                t.AppUserId.HasValue ? new[] { t.AppUserId.Value } : Array.Empty<int>(),
                t.EmailNotifications && !string.IsNullOrWhiteSpace(t.Email) ? new[] { new EpostaAlici(t.Email!, t.FullName) } : Array.Empty<EpostaAlici>()));
        }

        private async Task YoneticiyeAsync(BildirimMesaji mesaj)
        {
            var yoneticiler = await _users.GetUsersInRoleAsync(AppRoles.Admin);
            var epostalar = _smtp.NotifyTo
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => new EpostaAlici(a.Trim(), "Marvel Pilates"))
                .ToList();
            _kuyruk.Ekle(new BildirimIsi(mesaj, yoneticiler.Select(u => u.Id).ToList(), epostalar));
        }

        private static string Saat(DateTime d) => d.ToString("HH:mm", Tr);
        private static string Egitmen(NotificationTarget t) => string.IsNullOrWhiteSpace(t.InstructorName) ? "" : $" (eğitmen: {t.InstructorName})";
        private static string DersBilgisi(NotificationTarget t) =>
            $"{t.StartTime.ToString("d MMMM dddd HH:mm", Tr)} {Etiket.Ders(t.ClassType)}{Egitmen(t)}";
    }
}
