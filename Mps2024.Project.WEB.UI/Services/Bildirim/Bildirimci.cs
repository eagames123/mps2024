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
        private readonly ICustomerService _musteriler;

        public Bildirimci(BildirimKuyrugu kuyruk, INotificationService bildirim, ISiteContentService icerik,
            UserManager<AppUser> users, IPackageService paketler, IOptions<SmtpSettings> smtp, ICustomerService musteriler)
        {
            _musteriler = musteriler;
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
            $"hatirlatma-{t.ReservationId}"), sms: true);

        /// <summary>Dersten birkaç saat önce (süre Ayarlar'da: ReminderHoursBefore).</summary>
        public void DersOncesiHatirlatma(NotificationTarget t) => Musteriye(t, new BildirimMesaji(
            "Dersiniz yaklaşıyor",
            $"Bugün {Saat(t.StartTime)} {Etiket.Ders(t.ClassType)} dersiniz var{Egitmen(t)}. Görüşmek üzere!",
            "/hesabim",
            $"hatirlatma-{t.ReservationId}"), sms: true);

        /// <summary>Panelden müşteriye toplu ders planlandı: tek bildirimde tüm tarihler.</summary>
        public void DersPlanlandi(int customerId, IReadOnlyList<DateTime> tarihler, Entities.Entities.Enums.ClassType tur)
        {
            var c = _musteriler.GetById(customerId);
            if (c == null || tarihler.Count == 0) return;
            var gelecek = tarihler.Where(t => t > Business.StudioClock.Now).OrderBy(t => t).ToList();
            if (gelecek.Count == 0) return;
            var liste = string.Join(", ", gelecek.Take(12).Select(t => t.ToString("d MMMM ddd HH:mm", Tr)));
            if (gelecek.Count > 12) liste += $" ve {gelecek.Count - 12} ders daha";
            var mesaj = new BildirimMesaji(
                gelecek.Count == 1 ? "Dersiniz planlandı" : $"{gelecek.Count} dersiniz planlandı",
                $"{Etiket.Ders(tur)} derslerinizin tarihleri: {liste}. Tüm derslerinizi Hesabım sayfasında görebilirsiniz.",
                "/hesabim",
                $"plan-{c.id}");
            MusteriyeGonder(c.AppUserId, c.EmailNotifications ? c.Email : null, c.FullName, null, mesaj);
        }

        /// <summary>Ders tarihi/saati panelden değiştirildi.</summary>
        public void DersTasindi(int reservationId, string aciklama)
        {
            var t = _bildirim.GetReservation(reservationId);
            if (t == null || t.StartTime <= Business.StudioClock.Now) return;
            Musteriye(t, new BildirimMesaji(
                "Ders saatiniz değişti",
                $"Dersinizin yeni zamanı: {DersBilgisi(t)}. Sorunuz olursa bizi arayın: {_icerik.Metin("iletisim.telefon")}.",
                "/hesabim",
                $"tasima-{t.ReservationId}"), sms: true);
        }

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
            metin += $" Paketinizi yenilemek için bizi arayın: {_icerik.Metin("iletisim.telefon")}.";

            var mesaj = new BildirimMesaji(baslik, metin, "/hesabim", $"paket-{c.id}");
            MusteriyeGonder(c.AppUserId, c.EmailNotifications ? c.Email : null, c.FullName, c.Phone, mesaj);
        }

        /// <summary>Hesabım / panel "Deneme bildirimi gönder" düğmesi.</summary>
        public void DenemePush(int appUserId) => _kuyruk.Ekle(new BildirimIsi(
            new BildirimMesaji("Bildirimler açık", "Marvel Pilates bildirimleri bu cihaza gelecek.", "/", "deneme"),
            new[] { appUserId }, Array.Empty<EpostaAlici>()));

        /// <param name="sms">SMS servisi açıksa SMS de gitsin mi (hatırlatma, saat değişikliği, paket yenileme).</param>
        private void Musteriye(NotificationTarget t, BildirimMesaji mesaj, bool sms = false)
            => MusteriyeGonder(t.AppUserId, t.EmailNotifications ? t.Email : null, t.FullName, sms ? t.Phone : null, mesaj);

        private void MusteriyeGonder(int? appUserId, string? email, string ad, string? telefon, BildirimMesaji mesaj)
        {
            _kuyruk.Ekle(new BildirimIsi(mesaj,
                appUserId.HasValue ? new[] { appUserId.Value } : Array.Empty<int>(),
                !string.IsNullOrWhiteSpace(email) ? new[] { new EpostaAlici(email!, ad) } : Array.Empty<EpostaAlici>(),
                !string.IsNullOrWhiteSpace(telefon) ? new[] { telefon! } : null));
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
