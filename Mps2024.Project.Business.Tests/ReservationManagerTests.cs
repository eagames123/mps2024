using Mps2024.Project.Business.Tests.Infrastructure;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;
using static Mps2024.Project.Business.Tests.Infrastructure.TestDb;

namespace Mps2024.Project.Business.Tests
{
    public class ReservationManagerTests : IDisposable
    {
        private readonly TestDb _db = new();

        public void Dispose() => _db.Dispose();

        // ---------------- Book: genel kontroller ----------------

        [Fact]
        public void Book_DersYoksa_Basarisiz()
        {
            var c = _db.AddCustomer();

            var r = _db.Reservations().Book(999, c.id);

            Assert.False(r.Success);
            Assert.Equal("Ders bulunamadı veya iptal edilmiş.", r.Message);
        }

        [Fact]
        public void Book_IptalEdilmisDers_Basarisiz()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2), isCancelled: true);

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.False(r.Success);
            Assert.Equal("Ders bulunamadı veya iptal edilmiş.", r.Message);
        }

        [Fact]
        public void Book_MusteriYoksa_Basarisiz()
        {
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, 999);

            Assert.False(r.Success);
            Assert.Equal("Müşteri bulunamadı.", r.Message);
        }

        [Fact]
        public void Book_PasifMusteri_Basarisiz()
        {
            var c = _db.AddCustomer(isActive: false);
            _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.False(r.Success);
            Assert.Equal("Müşteri pasif durumda.", r.Message);
        }

        [Fact]
        public void Book_AyniDerseIkinciKayit_Basarisiz()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2));
            Assert.True(_db.Reservations().Book(s.id, c.id).Success);

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.False(r.Success);
            Assert.Equal("Bu derse zaten kayıtlı.", r.Message);
            Assert.Single(_db.AllReservations());
        }

        [Fact]
        public void Book_KontenjanDolu_Basarisiz()
        {
            var s = _db.AddSession(Day(2), capacity: 1);
            var c1 = _db.AddCustomer();
            var c2 = _db.AddCustomer();
            _db.AddPackage(c1.id);
            _db.AddPackage(c2.id);
            Assert.True(_db.Reservations().Book(s.id, c1.id).Success);

            var r = _db.Reservations().Book(s.id, c2.id);

            Assert.False(r.Success);
            Assert.Equal("Bu derste boş yer kalmadı.", r.Message);
        }

        [Fact]
        public void Book_IptalEdilenKayitKontenjandaSayilmaz()
        {
            var s = _db.AddSession(Day(2), capacity: 1);
            var c1 = _db.AddCustomer();
            var c2 = _db.AddCustomer();
            _db.AddReservation(s.id, c1.id, null, ReservationStatus.Cancelled);
            _db.AddPackage(c2.id);

            var r = _db.Reservations().Book(s.id, c2.id);

            Assert.True(r.Success, r.Message);
        }

        // ---------------- Book: paket seçimi ve ders düşme ----------------

        [Fact]
        public void Book_PaketOtomatikSecilir_DersDuser()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 8);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.True(r.Success, r.Message);
            Assert.Contains("Pakette kalan ders: 7.", r.Message);
            var res = _db.FindReservation(r.Id!.Value)!;
            Assert.Equal(p.id, res.CustomerPackageId);
            Assert.True(res.DeductsLesson);
            Assert.Equal(ReservationStatus.Reserved, res.Status);
            Assert.Equal(7, _db.Packages().GetCustomerPackage(p.id)!.RemainingLessons);
        }

        [Fact]
        public void Book_PaketYok_YoneticiMesaji()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.False(r.Success);
            Assert.Equal("Müşterinin bu ders için geçerli paketi veya kalan dersi yok.", r.Message);
        }

        [Fact]
        public void Book_PaketYok_MusteriMesaji()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, byCustomer: true);

            Assert.False(r.Success);
            Assert.StartsWith("Bu ders için geçerli paketiniz", r.Message);
        }

        [Fact]
        public void Book_PaketteDersKalmadiysa_OtomatikSecimBasarisiz()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 1);
            var eski = _db.AddSession(Day(-1));
            _db.AddReservation(eski.id, c.id, p.id, ReservationStatus.Attended);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.False(r.Success);
        }

        [Fact]
        public void Book_PaketsizKayit_DersDusmez()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, withoutPackage: true);

            Assert.True(r.Success, r.Message);
            Assert.Contains("(Paketten düşmeyen kayıt.)", r.Message);
            var res = _db.FindReservation(r.Id!.Value)!;
            Assert.Null(res.CustomerPackageId);
            Assert.False(res.DeductsLesson);
        }

        [Fact]
        public void Book_IptalEdilmisKayitYenidenAcilir_YeniSatirEklenmez()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2));
            var eski = _db.AddReservation(s.id, c.id, p.id, ReservationStatus.Cancelled, deducts: false);

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.True(r.Success, r.Message);
            Assert.Equal(eski.id, r.Id);
            var res = Assert.Single(_db.AllReservations());
            Assert.Equal(ReservationStatus.Reserved, res.Status);
            Assert.True(res.DeductsLesson);
            Assert.Null(res.CancelledAt);
            Assert.Null(res.CancelledBy);
        }

        // ---------------- Book: seçilen paket ----------------

        [Fact]
        public void Book_SecilenPaketBaskaMusterinin_Basarisiz()
        {
            var c = _db.AddCustomer();
            var baska = _db.AddCustomer();
            var p = _db.AddPackage(baska.id);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, p.id);

            Assert.False(r.Success);
            Assert.Equal("Paket bulunamadı.", r.Message);
        }

        [Fact]
        public void Book_SecilenPaketIptal_Basarisiz()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, isCancelled: true);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, p.id);

            Assert.False(r.Success);
            Assert.Equal("Bu paket iptal edilmiş.", r.Message);
        }

        [Theory]
        [InlineData(-5)] // paket başlamadan önce
        [InlineData(40)] // paket bittikten sonra
        public void Book_SecilenPaketTarihDisinda_Basarisiz(int gun)
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, start: Day(-1), end: Day(30));
            var s = _db.AddSession(Day(gun));

            var r = _db.Reservations().Book(s.id, c.id, p.id);

            Assert.False(r.Success);
            Assert.StartsWith("Ders tarihi paketin geçerlilik süresi dışında", r.Message);
        }

        [Fact]
        public void Book_SecilenPaketDersTuruUymuyor_Basarisiz()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, type: ClassType.MatPilates);
            var s = _db.AddSession(Day(2), ClassType.AletliPilates);

            var r = _db.Reservations().Book(s.id, c.id, p.id);

            Assert.False(r.Success);
            Assert.Equal("Bu paket bu ders türü için geçerli değil.", r.Message);
        }

        [Fact]
        public void Book_SecilenPaketteDersKalmadi_Basarisiz()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 1);
            var eski = _db.AddSession(Day(-1));
            _db.AddReservation(eski.id, c.id, p.id, ReservationStatus.Attended);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, p.id);

            Assert.False(r.Success);
            Assert.Equal("Bu pakette kalan ders yok.", r.Message);
        }

        [Fact]
        public void Book_SecilenPaketKullanilir_OtomatikSecimYapilmaz()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, end: Day(5));            // otomatik seçim bunu alırdı (bitişi en yakın)
            var secilen = _db.AddPackage(c.id, end: Day(60));
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, secilen.id);

            Assert.True(r.Success, r.Message);
            Assert.Equal(secilen.id, _db.FindReservation(r.Id!.Value)!.CustomerPackageId);
        }

        // ---------------- Book: müşterinin kendi kaydı ----------------

        [Fact]
        public void Book_MusteriKaydiKapali_Basarisiz()
        {
            _db.SetSetting(StudioSettingKeys.CustomerSelfBooking, false);
            var c = _db.AddCustomer();
            _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, byCustomer: true);

            Assert.False(r.Success);
            Assert.StartsWith("Ders kaydı şu an yalnızca stüdyo üzerinden", r.Message);
        }

        [Fact]
        public void Book_MusteriGecmisDerseKayitOlamaz()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, start: Day(-10));
            var s = _db.AddSession(Day(-1));

            var r = _db.Reservations().Book(s.id, c.id, byCustomer: true);

            Assert.False(r.Success);
            Assert.Equal("Başlamış veya geçmiş bir derse kayıt yapılamaz.", r.Message);
        }

        [Fact]
        public void Book_YoneticiGecmisDerseKayitYapabilir()
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id, start: Day(-10));
            var s = _db.AddSession(Day(-1));

            var r = _db.Reservations().Book(s.id, c.id);

            Assert.True(r.Success, r.Message);
        }

        [Fact]
        public void Book_MusteriPaketsizKayitYapamaz()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));

            var r = _db.Reservations().Book(s.id, c.id, byCustomer: true, withoutPackage: true);

            Assert.False(r.Success);
            Assert.Equal("Paketsiz kayıt yalnızca stüdyo tarafından yapılabilir.", r.Message);
        }

        [Theory]
        [InlineData(true, false)]  // özel ders
        [InlineData(false, true)]  // sitede "Dolu" gösterilen ders
        public void Book_MusteriOzelVeyaDoluGorunenDerseKayitOlamaz(bool isPrivate, bool showAsFull)
        {
            var c = _db.AddCustomer();
            _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2), isPrivate: isPrivate, showAsFull: showAsFull);

            var musteri = _db.Reservations().Book(s.id, c.id, byCustomer: true);
            var yonetici = _db.Reservations().Book(s.id, c.id);

            Assert.False(musteri.Success);
            Assert.Equal("Bu ders kayda açık değil. Bilgi için lütfen bizi arayın.", musteri.Message);
            Assert.True(yonetici.Success, yonetici.Message);
        }

        // ---------------- Cancel ----------------

        [Fact]
        public void Cancel_KayitYok_Basarisiz()
        {
            var r = _db.Reservations().Cancel(999, deductLesson: false);

            Assert.False(r.Success);
            Assert.Equal("Kayıt bulunamadı.", r.Message);
        }

        [Fact]
        public void Cancel_ZatenIptal_Basarisiz()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, null, ReservationStatus.Cancelled);

            var r = _db.Reservations().Cancel(res.id, deductLesson: false);

            Assert.False(r.Success);
            Assert.Equal("Kayıt zaten iptal edilmiş.", r.Message);
        }

        [Fact]
        public void Cancel_YoneticiDersiIadeEder_PaketeGeriEklenir()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 8);
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, p.id);
            Assert.Equal(7, _db.Packages().GetCustomerPackage(p.id)!.RemainingLessons);

            var r = _db.Reservations().Cancel(res.id, deductLesson: false);

            Assert.True(r.Success, r.Message);
            Assert.Equal("Kayıt iptal edildi; ders pakete geri eklendi.", r.Message);
            var guncel = _db.FindReservation(res.id)!;
            Assert.Equal(ReservationStatus.Cancelled, guncel.Status);
            Assert.False(guncel.DeductsLesson);
            Assert.Equal("Yönetici", guncel.CancelledBy);
            Assert.NotNull(guncel.CancelledAt);
            Assert.Equal(8, _db.Packages().GetCustomerPackage(p.id)!.RemainingLessons);
        }

        [Fact]
        public void Cancel_YoneticiDersiDusurur_PakettenDusmeyeDevamEder()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 8);
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, p.id);

            var r = _db.Reservations().Cancel(res.id, deductLesson: true);

            Assert.True(r.Success, r.Message);
            Assert.Equal("Kayıt iptal edildi; ders paketten düştü.", r.Message);
            Assert.True(_db.FindReservation(res.id)!.DeductsLesson);
            Assert.Equal(7, _db.Packages().GetCustomerPackage(p.id)!.RemainingLessons);
        }

        [Fact]
        public void Cancel_PaketsizKayitDusurulemez()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, null);

            var r = _db.Reservations().Cancel(res.id, deductLesson: true);

            Assert.True(r.Success, r.Message);
            Assert.False(_db.FindReservation(res.id)!.DeductsLesson);
        }

        [Fact]
        public void Cancel_MusteriIptaliVarsayilanKapali()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, p.id);

            var r = _db.Reservations().Cancel(res.id, deductLesson: false, byCustomer: true);

            Assert.False(r.Success);
            Assert.Equal("İptal için lütfen stüdyoyu arayın.", r.Message);
            Assert.Equal(ReservationStatus.Reserved, _db.FindReservation(res.id)!.Status);
        }

        [Fact]
        public void Cancel_MusteriIptali_DersHicDusmez()
        {
            _db.SetSetting(StudioSettingKeys.CustomerSelfCancel, true);
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id);
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, p.id);

            // Müşteri "düşsün" gönderse bile düşmez
            var r = _db.Reservations().Cancel(res.id, deductLesson: true, byCustomer: true);

            Assert.True(r.Success, r.Message);
            var guncel = _db.FindReservation(res.id)!;
            Assert.False(guncel.DeductsLesson);
            Assert.Equal("Müşteri", guncel.CancelledBy);
        }

        [Fact]
        public void Cancel_MusteriGecmisDersiIptalEdemez()
        {
            _db.SetSetting(StudioSettingKeys.CustomerSelfCancel, true);
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, start: Day(-10));
            var s = _db.AddSession(Day(-1));
            var res = _db.AddReservation(s.id, c.id, p.id);

            var r = _db.Reservations().Cancel(res.id, deductLesson: false, byCustomer: true);

            Assert.False(r.Success);
            Assert.Equal("Başlamış veya geçmiş bir ders iptal edilemez.", r.Message);
        }

        // ---------------- Yoklama ve düşme kararı ----------------

        [Fact]
        public void SetStatus_IptalDurumuBuradanVerilemez()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(-1));
            var res = _db.AddReservation(s.id, c.id, null);

            var r = _db.Reservations().SetStatus(res.id, ReservationStatus.Cancelled);

            Assert.False(r.Success);
        }

        [Fact]
        public void SetStatus_IptalEdilmisKayittaYoklamaAlinamaz()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(-1));
            var res = _db.AddReservation(s.id, c.id, null, ReservationStatus.Cancelled);

            var r = _db.Reservations().SetStatus(res.id, ReservationStatus.Attended);

            Assert.False(r.Success);
            Assert.Equal(ReservationStatus.Cancelled, _db.FindReservation(res.id)!.Status);
        }

        [Theory]
        [InlineData(ReservationStatus.Attended, "Geldi olarak işaretlendi.")]
        [InlineData(ReservationStatus.NoShow, "Gelmedi olarak işaretlendi.")]
        [InlineData(ReservationStatus.Reserved, "Yoklama geri alındı.")]
        public void SetStatus_YoklamaKaydedilir_DersDusmeyeDevamEder(ReservationStatus durum, string mesaj)
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 8, start: Day(-10));
            var s = _db.AddSession(Day(-1));
            var res = _db.AddReservation(s.id, c.id, p.id);

            var r = _db.Reservations().SetStatus(res.id, durum);

            Assert.True(r.Success, r.Message);
            Assert.Equal(mesaj, r.Message);
            Assert.Equal(durum, _db.FindReservation(res.id)!.Status);
            Assert.Equal(1, _db.Packages().GetUsedLessons(p.id));
        }

        [Fact]
        public void SetDeducts_PaketsizKayitDusurulemez()
        {
            var c = _db.AddCustomer();
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, null);

            var r = _db.Reservations().SetDeducts(res.id, true);

            Assert.False(r.Success);
            Assert.Equal("Bu kayıt bir pakete bağlı değil.", r.Message);
        }

        [Fact]
        public void SetDeducts_IptalSonrasiDersDusurulebilir()
        {
            var c = _db.AddCustomer();
            var p = _db.AddPackage(c.id, totalLessons: 8);
            var s = _db.AddSession(Day(2));
            var res = _db.AddReservation(s.id, c.id, p.id, ReservationStatus.Cancelled, deducts: false);
            Assert.Equal(0, _db.Packages().GetUsedLessons(p.id));

            var r = _db.Reservations().SetDeducts(res.id, true);

            Assert.True(r.Success, r.Message);
            Assert.Equal(1, _db.Packages().GetUsedLessons(p.id));
        }
    }
}
