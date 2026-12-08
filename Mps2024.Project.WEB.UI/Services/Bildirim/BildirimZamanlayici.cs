using Mps2024.Project.Business;
using Mps2024.Project.Business.Abstract;

namespace Mps2024.Project.WEB.UI.Services.Bildirim
{
    /// <summary>
    /// 5 dakikada bir zamanı gelen bildirimleri kuyruğa ekler (her biri NotificationLogs ile bir kez):
    /// - Önceki akşam 20:00'den sonra: yarınki dersler için hatırlatma
    /// - Dersten X saat önce (Ayarlar: ReminderHoursBefore, varsayılan 1 (kullanıcı kararı 8 Ara 2026); 0 = kapalı): hatırlatma (ders bundan kısa süre önce ayırtıldıysa gönderilmez)
    /// - 09:00-21:00 arası: paketinde N ders kalan (Ayarlar: PackageWarnRemaining, varsayılan 2 → 2 ve 1 kalınca ayrı ayrı) /
    ///   dersi biten / 7 gün içinde biten paket. "Kalan" = yapılacak ders (planlanmamış + ileri tarihli planlı dersler)
    /// Not: Paylaşımlı hostingde site uzun süre ziyaret edilmezse uyuyabilir; o sırada bu servis de durur
    /// (canlıda dışarıdan düzenli "ping" ya da hosting'in "always on" ayarı gerekir, notlarda).
    /// </summary>
    public class BildirimZamanlayici : BackgroundService
    {
        private static readonly TimeSpan Aralik = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<BildirimZamanlayici> _log;

        public BildirimZamanlayici(IServiceScopeFactory scopes, ILogger<BildirimZamanlayici> log)
        {
            _scopes = scopes;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); // site açılışı bitsin
                using var timer = new PeriodicTimer(Aralik);
                do
                {
                    try
                    {
                        Calistir();
                    }
                    catch (Exception ex)
                    {
                        _log.LogError(ex, "Zamanlanmış bildirimler kontrol edilemedi.");
                    }
                } while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
            {
                // site kapanıyor
            }
        }

        /// <summary>Bir kontrol turu (test için de çağrılabilir).</summary>
        public void Calistir()
        {
            using var scope = _scopes.CreateScope();
            var sp = scope.ServiceProvider;
            var servis = sp.GetRequiredService<INotificationService>();
            var paketler = sp.GetRequiredService<IPackageService>();
            var bildirimci = sp.GetRequiredService<Bildirimci>();
            var ayarlar = sp.GetRequiredService<IStudioSettingService>();
            var now = StudioClock.Now;
            var saatOnce = Math.Clamp(ayarlar.GetInt(Entities.Entities.Concrete.StudioSettingKeys.ReminderHoursBefore, 1), 0, 12);
            var paketEsik = Math.Clamp(ayarlar.GetInt(Entities.Entities.Concrete.StudioSettingKeys.PackageWarnRemaining, 2), 0, 10);

            // 1) Önceki akşam hatırlatması
            if (now.Hour >= 20)
            {
                var yarin = now.Date.AddDays(1);
                foreach (var t in servis.GetReservationsStarting(yarin, yarin.AddDays(1).AddTicks(-1)))
                {
                    // Bu akşam ayırttıysa az önce "Dersiniz ayrıldı" bildirimi aldı
                    if (t.ReservationCreatedAt >= now.Date.AddHours(19)) continue;
                    if (servis.TryMarkSent($"aksam:{t.ReservationId}:{t.StartTime:yyyyMMddHHmm}"))
                        bildirimci.AksamHatirlatmasi(t);
                }
            }

            // 2) Dersten X saat önce hatırlatma (varsayılan 1 saat)
            foreach (var t in saatOnce == 0 ? Enumerable.Empty<Business.Results.NotificationTarget>() : servis.GetReservationsStarting(now, now.AddHours(saatOnce)))
            {
                if (t.ReservationCreatedAt > t.StartTime.AddHours(-saatOnce)) continue;
                if (servis.TryMarkSent($"2saat:{t.ReservationId}:{t.StartTime:yyyyMMddHHmm}"))
                    bildirimci.DersOncesiHatirlatma(t);
            }

            // 3) Paket bitiyor (gece rahatsız etmesin)
            if (now.Hour >= 9 && now.Hour < 21)
            {
                foreach (var p in paketler.GetEndingSoon(7, paketEsik))
                {
                    var c = p.Package.Customer;
                    if (c == null || !c.IsActive) continue;
                    // Müşterinin kullanılabilir başka paketi varsa uyarmaya gerek yok
                    if (paketler.GetCustomerPackages(c.id).Any(o => o.Package.id != p.Package.id && o.IsUsable)) continue;

                    var kalan = p.LessonsLeft;
                    var dersAzaldi = kalan <= paketEsik;
                    var anahtar = dersAzaldi
                        ? $"paket-ders:{p.Package.id}:{kalan}"
                        : $"paket-tarih:{p.Package.id}:{p.Package.EndDate:yyyyMMdd}";
                    if (servis.TryMarkSent(anahtar))
                        bildirimci.PaketBitiyor(c, p.Package.Name, kalan, p.Package.EndDate, dersAzaldi);
                }
            }

            servis.CleanupLogs(now.AddDays(-60));
        }
    }
}
