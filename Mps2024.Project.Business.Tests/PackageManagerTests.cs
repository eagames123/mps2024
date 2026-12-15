using Mps2024.Project.Business.Results;
using Mps2024.Project.Business.Tests.Infrastructure;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using static Mps2024.Project.Business.Tests.Infrastructure.TestDb;

namespace Mps2024.Project.Business.Tests
{
    public class PackageManagerTests : IDisposable
    {
        private readonly TestDb _db = new();

        public void Dispose() => _db.Dispose();

        // ---------------- Paket tanımları ----------------

        [Theory]
        [InlineData("", 8, 30, null, "Paket adı boş olamaz.")]
        [InlineData("8 Ders", 0, 30, null, "Ders sayısı 1 ile 500 arasında olmalı.")]
        [InlineData("8 Ders", 501, 30, null, "Ders sayısı 1 ile 500 arasında olmalı.")]
        [InlineData("8 Ders", 8, 0, null, "Geçerlilik 1 ile 1000 gün arasında olmalı.")]
        [InlineData("8 Ders", 8, 1001, null, "Geçerlilik 1 ile 1000 gün arasında olmalı.")]
        [InlineData("8 Ders", 8, 30, -1.0, "Fiyat eksi olamaz.")]
        public void AddDefinition_GecersizTanim_Basarisiz(string ad, int ders, int gun, double? fiyat, string mesaj)
        {
            var d = new PackageDefinition { Name = ad, LessonCount = ders, ValidityDays = gun, Price = (decimal?)fiyat };

            var r = _db.Packages().AddDefinition(d);

            Assert.False(r.Success);
            Assert.Equal(mesaj, r.Message);
        }

        [Fact]
        public void AddDefinition_GecerliTanim_AdKirpilir()
        {
            var r = _db.Packages().AddDefinition(new PackageDefinition { Name = "  12 Ders  ", LessonCount = 12, ValidityDays = 45 });

            Assert.True(r.Success, r.Message);
            Assert.Equal("12 Ders", _db.Packages().GetDefinition(r.Id!.Value)!.Name);
        }

        // ---------------- Paket satışı ----------------

        [Fact]
        public void SellPackage_BitisTarihi_BaslangicArtiGecerlilikEksiBir()
        {
            var c = _db.AddCustomer();
            var d = _db.AddDefinition(lessonCount: 8, validityDays: 30, type: ClassType.MatPilates, name: "Mat 8");
            var baslangic = new DateTime(2026, 12, 1, 15, 30, 0);

            var r = _db.Packages().SellPackage(c.id, d.id, baslangic, 2400m, "  nakit  ");

            Assert.True(r.Success, r.Message);
            var p = _db.Packages().GetCustomerPackage(r.Id!.Value)!.Package;
            Assert.Equal(new DateTime(2026, 12, 1), p.StartDate);
            Assert.Equal(new DateTime(2026, 12, 30), p.EndDate);
            Assert.Equal(8, p.TotalLessons);
            Assert.Equal("Mat 8", p.Name);
            Assert.Equal(ClassType.MatPilates, p.ClassType);
            Assert.Equal(2400m, p.PaidAmount);
            Assert.Equal("nakit", p.Note);
        }

        [Fact]
        public void SellPackage_TanimSonradanDegisirse_SatilanPaketEtkilenmez()
        {
            var c = _db.AddCustomer();
            var d = _db.AddDefinition(lessonCount: 8, validityDays: 30);
            var r = _db.Packages().SellPackage(c.id, d.id, StudioClock.Today, null, null);

            d.LessonCount = 12;
            d.ValidityDays = 60;
            Assert.True(_db.Packages().UpdateDefinition(d).Success);

            var p = _db.Packages().GetCustomerPackage(r.Id!.Value)!.Package;
            Assert.Equal(8, p.TotalLessons);
            Assert.Equal(StudioClock.Today.AddDays(29), p.EndDate);
        }

        [Fact]
        public void SellPackage_PasifMusteri_Basarisiz()
        {
            var c = _db.AddCustomer(isActive: false);
            var d = _db.AddDefinition();

            var r = _db.Packages().SellPackage(c.id, d.id, StudioClock.Today, null, null);

            Assert.False(r.Success);
        }

        [Fact]
        public void SellPackage_SatistanKalkmisTanim_Basarisiz()
        {
            var c = _db.AddCustomer();
            var d = _db.AddDefinition(isActive: false);

            var r = _db.Packages().SellPackage(c.id, d.id, StudioClock.Today, null, null);

            Assert.False(r.Success);
            Assert.Equal("Bu paket artık satışta değil.", r.Message);
        }

        [Fact]
        public void SellPackage_EksiOdeme_Basarisiz()
        {
            var c = _db.AddCustomer();
            var d = _db.AddDefinition();

            var r = _db.Packages().SellPackage(c.id, d.id, StudioClock.Today, -1m, null);

            Assert.False(r.Success);
            Assert.Equal("Ödenen tutar eksi olamaz.", r.Message);
        }

        // ---------------- İptal ve süre uzatma ----------------

        [Fact]
        public void CancelPackage_IkinciKez_Basarisiz()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id);

            Assert.True(_db.Packages().CancelPackage(p.id).Success);
            var r = _db.Packages().CancelPackage(p.id);

            Assert.False(r.Success);
            Assert.Equal("Paket zaten iptal edilmiş.", r.Message);
        }

        [Fact]
        public void ChangeEndDate_BaslangictanOnce_Basarisiz()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, start: Day(0), end: Day(30));

            var r = _db.Packages().ChangeEndDate(p.id, Day(-1));

            Assert.False(r.Success);
        }

        [Fact]
        public void ChangeEndDate_Uzatma_SaatAtilir()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, start: Day(0), end: Day(30));

            var r = _db.Packages().ChangeEndDate(p.id, Day(45, hour: 18));

            Assert.True(r.Success, r.Message);
            Assert.Equal(Day(45).Date, _db.Packages().GetCustomerPackage(p.id)!.Package.EndDate);
        }

        // ---------------- Ders sayıları ----------------

        [Fact]
        public void GetUsedLessons_YalnizcaDusenKayitlarSayilir()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, start: Day(-10));
            _db.AddReservation(_db.AddSession(Day(-3)).id, c.id, p.id, ReservationStatus.Attended);
            _db.AddReservation(_db.AddSession(Day(-2)).id, c.id, p.id, ReservationStatus.NoShow);
            _db.AddReservation(_db.AddSession(Day(2)).id, c.id, p.id, ReservationStatus.Reserved);
            _db.AddReservation(_db.AddSession(Day(3)).id, c.id, p.id, ReservationStatus.Cancelled, deducts: true);  // geç iptal: düşer
            _db.AddReservation(_db.AddSession(Day(4)).id, c.id, p.id, ReservationStatus.Cancelled, deducts: false); // iade edildi
            _db.AddReservation(_db.AddSession(Day(5)).id, c.id, null, ReservationStatus.Reserved);                // paketsiz

            Assert.Equal(4, _db.Packages().GetUsedLessons(p.id));
        }

        [Fact]
        public void Ozet_KullanilanKalanVeIleriTarihliDersler()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 8, start: Day(-10));
            _db.AddReservation(_db.AddSession(Day(-3)).id, c.id, p.id, ReservationStatus.Attended);
            _db.AddReservation(_db.AddSession(Day(-2)).id, c.id, p.id, ReservationStatus.NoShow);
            _db.AddReservation(_db.AddSession(Day(2)).id, c.id, p.id);
            _db.AddReservation(_db.AddSession(Day(3)).id, c.id, p.id);
            _db.AddReservation(_db.AddSession(Day(4)).id, c.id, p.id, ReservationStatus.Cancelled, deducts: true);

            var s = _db.Packages().GetCustomerPackage(p.id)!;

            Assert.Equal(5, s.UsedLessons);
            Assert.Equal(3, s.RemainingLessons);   // planlanabilecek ders
            Assert.Equal(2, s.UpcomingLessons);    // iptal edilen ileri tarihli ders sayılmaz
            Assert.Equal(5, s.LessonsLeft);        // 3 planlanmamış + 2 planlı
            Assert.Equal(3, s.DoneLessons);
            Assert.True(s.IsUsable);
        }

        [Fact]
        public void Ozet_KalanDersEksiyeDusmez()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 1, start: Day(-10));
            _db.AddReservation(_db.AddSession(Day(-3)).id, c.id, p.id, ReservationStatus.Attended);
            _db.AddReservation(_db.AddSession(Day(-2)).id, c.id, p.id, ReservationStatus.Attended);

            var s = _db.Packages().GetCustomerPackage(p.id)!;

            Assert.Equal(0, s.RemainingLessons);
            Assert.False(s.IsUsable);
        }

        [Fact]
        public void Ozet_SuresiBitenVeIptalPaketKullanilamaz()
        {
            var c = _db.AddCustomer();
            var bitmis = _db.AddPackage(c.id, start: Day(-40), end: Day(-1));
            var iptal = _db.AddPackage(c.id, isCancelled: true);
            var bugunBiten = _db.AddPackage(c.id, start: Day(-30), end: Day(0));

            var pm = _db.Packages();
            Assert.True(pm.GetCustomerPackage(bitmis.id)!.IsExpired);
            Assert.False(pm.GetCustomerPackage(bitmis.id)!.IsUsable);
            Assert.False(pm.GetCustomerPackage(iptal.id)!.IsUsable);
            Assert.False(pm.GetCustomerPackage(bugunBiten.id)!.IsExpired); // son gün dahil
            Assert.True(pm.GetCustomerPackage(bugunBiten.id)!.IsUsable);
        }

        // ---------------- Uygun paket seçimi ----------------

        [Fact]
        public void FindUsablePackage_DersTuruneOzelPaketOnceGelir()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, type: null, end: Day(5));                        // bitişi daha yakın ama genel
            var ozel = _db.AddPackage(c.id, type: ClassType.AletliPilates, end: Day(60));

            var p = _db.Packages().FindUsablePackage(c.id, ClassType.AletliPilates, Day(2));

            Assert.Equal(ozel.id, p!.Package.id);
        }

        [Fact]
        public void FindUsablePackage_BitisiEnYakinOlanSecilir()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, end: Day(60));
            var yakin = _db.AddPackage(c.id, end: Day(10));

            var p = _db.Packages().FindUsablePackage(c.id, ClassType.MatPilates, Day(2));

            Assert.Equal(yakin.id, p!.Package.id);
        }

        [Fact]
        public void FindUsablePackage_DersiBitmisPaketAtlanir()
        {
            var c = _db.AddCustomer();
            var dolu = _db.AddPackage(c.id, totalLessons: 1, end: Day(10));
            _db.AddReservation(_db.AddSession(Day(-1)).id, c.id, dolu.id, ReservationStatus.Attended);
            var diger = _db.AddPackage(c.id, end: Day(60));

            var p = _db.Packages().FindUsablePackage(c.id, ClassType.MatPilates, Day(2));

            Assert.Equal(diger.id, p!.Package.id);
        }

        [Fact]
        public void FindUsablePackage_UygunPaketYoksaNull()
        {
            var c = _db.AddCustomer();
            var baska = _db.AddCustomer();
            _db.AddPackage(c.id, isCancelled: true);
            _db.AddPackage(c.id, type: ClassType.MatPilates);
            _db.AddPackage(c.id, start: Day(10), end: Day(40));
            _db.AddPackage(baska.id);

            var p = _db.Packages().FindUsablePackage(c.id, ClassType.AletliPilates, Day(2));

            Assert.Null(p);
        }

        [Fact]
        public void FindUsablePackage_PaketinSonGunuDahil()
        {
            var c = _db.AddCustomer();
            var pkg = _db.AddPackage(c.id, start: Day(0), end: Day(5));

            Assert.Equal(pkg.id, _db.Packages().FindUsablePackage(c.id, ClassType.MatPilates, Day(5, hour: 20))!.Package.id);
            Assert.Null(_db.Packages().FindUsablePackage(c.id, ClassType.MatPilates, Day(6, hour: 8)));
        }

        // ---------------- Müşteri listesi ve takip ----------------

        [Fact]
        public void GetCurrentPackages_KullanilabilirPaketYoksaEnSonPaketDoner()
        {
            var c1 = _db.AddCustomer();
            var c2 = _db.AddCustomer();
            _db.AddPackage(c1.id, end: Day(60));
            var c1Guncel = _db.AddPackage(c1.id, end: Day(10));
            _db.AddPackage(c2.id, start: Day(-90), end: Day(-60));
            var c2Son = _db.AddPackage(c2.id, start: Day(-40), end: Day(-10));
            _db.AddPackage(c2.id, isCancelled: true); // iptal paketler hiç dikkate alınmaz

            var map = _db.Packages().GetCurrentPackages(new[] { c1.id, c2.id, c1.id });

            Assert.Equal(c1Guncel.id, map[c1.id].Package.id);
            Assert.Equal(c2Son.id, map[c2.id].Package.id);
        }

        [Fact]
        public void GetEndingSoon_SuresiYaklasanVeyaDersiAzKalanlar()
        {
            var c = _db.AddCustomer();
            var yakinda = _db.AddPackage(c.id, end: Day(3));
            var azDers = _db.AddPackage(c.id, totalLessons: 2, end: Day(60));
            _db.AddReservation(_db.AddSession(Day(-1)).id, c.id, azDers.id, ReservationStatus.Attended);
            var planli = _db.AddPackage(c.id, totalLessons: 2, end: Day(60)); // tüm dersleri ileri tarihe planlı
            _db.AddReservation(_db.AddSession(Day(2)).id, c.id, planli.id);
            _db.AddReservation(_db.AddSession(Day(3)).id, c.id, planli.id);
            _db.AddPackage(c.id, end: Day(60));                                    // rahat paket
            _db.AddPackage(c.id, end: Day(2), isCancelled: true);

            var list = _db.Packages().GetEndingSoon(days: 7, maxRemaining: 1);

            Assert.Equal(new[] { yakinda.id, azDers.id }, list.Select(s => s.Package.id).ToArray());
            Assert.All(list, s => Assert.NotNull(s.Package.Customer));
        }

        // ---------------- Kayıt olunabilecek dersler ----------------

        [Fact]
        public void GetBookableSessionIds_PaketKapsamindakiBosDersler()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, type: ClassType.AletliPilates, start: Day(0), end: Day(10));
            var pm = _db.Packages();
            var paketler = pm.GetCustomerPackages(c.id);

            var uygun = Oturum(1, Day(2), ClassType.AletliPilates);
            var dolu = Oturum(2, Day(2), ClassType.AletliPilates, kapasite: 1, kayit: 1);
            var ozel = Oturum(3, Day(2), ClassType.AletliPilates, ozel: true);
            var doluGorunen = Oturum(4, Day(2), ClassType.AletliPilates, doluGoster: true);
            var baskaTur = Oturum(5, Day(2), ClassType.MatPilates);
            var tarihDisi = Oturum(6, Day(11), ClassType.AletliPilates);
            var sonGun = Oturum(7, Day(10, hour: 19), ClassType.AletliPilates);

            var ids = pm.GetBookableSessionIds(paketler, new[] { uygun, dolu, ozel, doluGorunen, baskaTur, tarihDisi, sonGun });

            Assert.Equal(new[] { 1, 7 }, ids.OrderBy(x => x).ToArray());
        }

        [Fact]
        public void GetBookableSessionIds_KullanilabilirPaketYoksaBos()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, isCancelled: true);
            var pm = _db.Packages();

            var ids = pm.GetBookableSessionIds(pm.GetCustomerPackages(c.id), new[] { Oturum(1, Day(2), ClassType.MatPilates) });

            Assert.Empty(ids);
        }

        private static ClassSessionSummary Oturum(int id, DateTime start, ClassType type, int kapasite = 3, int kayit = 0,
            bool ozel = false, bool doluGoster = false) => new()
        {
            Session = new ClassSession { id = id, StartTime = start, ClassType = type, Capacity = kapasite, IsPrivate = ozel, ShowAsFull = doluGoster },
            ActiveReservations = Enumerable.Range(0, kayit).Select(_ => new Reservation()).ToList()
        };
    }
}
