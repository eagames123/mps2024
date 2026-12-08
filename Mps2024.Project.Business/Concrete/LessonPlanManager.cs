using System.Globalization;
using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Concrete
{
    /// <summary>
    /// Toplu ders planlama (kayıt olan müşteriye o anda tarihleriyle ders girme), ders tarihi değiştirme ve
    /// saat çakışması uyarısı. Kural (kullanıcı, 8 Ara 2026): aynı saatte başka ders varsa uyarı verilir,
    /// kullanıcı onaylarsa yine eklenir. Müşterinin aynı saatte iki dersi olamaz (bu uyarı değil, hata).
    /// </summary>
    public class LessonPlanManager : ILessonPlanService
    {
        /// <summary>Bir planda en fazla kaç ders olabilir.</summary>
        private const int MaxLessons = 100;
        /// <summary>Çakışma ararken bakılan en uzun ders süresi (dakika; Validate ile aynı üst sınır).</summary>
        private const int MaxDuration = 240;

        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly IClassSessionDal _sessionDal;
        private readonly IReservationDal _reservationDal;
        private readonly ICustomerDal _customerDal;
        private readonly IPackageService _packages;
        private readonly IStudioSettingService _settings;

        public LessonPlanManager(IClassSessionDal sessionDal, IReservationDal reservationDal, ICustomerDal customerDal,
            IPackageService packages, IStudioSettingService settings)
        {
            _sessionDal = sessionDal;
            _reservationDal = reservationDal;
            _customerDal = customerDal;
            _packages = packages;
            _settings = settings;
        }

        public List<SessionConflict> FindConflicts(DateTime start, int durationMinutes, IEnumerable<int>? excludeSessionIds = null, int? customerId = null)
        {
            var end = start.AddMinutes(durationMinutes);
            var from = start.AddMinutes(-MaxDuration);
            var exclude = excludeSessionIds?.ToList() ?? new List<int>();

            var adaylar = _sessionDal.Query()
                .Where(s => !s.IsCancelled && s.StartTime < end && s.StartTime > from && !exclude.Contains(s.id))
                .Select(s => new
                {
                    s.id,
                    s.StartTime,
                    s.DurationMinutes,
                    s.ClassType,
                    Instructor = s.Instructor != null ? s.Instructor.FullName : null,
                    SameCustomer = customerId != null && s.Reservations.Any(r => r.CustomerId == customerId && r.Status != ReservationStatus.Cancelled)
                })
                .ToList();

            return adaylar
                .Where(s => s.StartTime.AddMinutes(s.DurationMinutes) > start)
                .OrderBy(s => s.StartTime)
                .Select(s => new SessionConflict
                {
                    SessionId = s.id,
                    StartTime = s.StartTime,
                    DurationMinutes = s.DurationMinutes,
                    ClassType = s.ClassType,
                    InstructorName = s.Instructor,
                    SameCustomer = s.SameCustomer
                })
                .ToList();
        }

        public ScheduleCheckResult Preview(LessonPlanRequest req)
        {
            ApplyDefaults(req);
            var customer = _customerDal.Query().FirstOrDefault(c => c.id == req.CustomerId);
            if (customer == null) return ScheduleCheckResult.Fail("Müşteri bulunamadı.");
            if (!customer.IsActive) return ScheduleCheckResult.Fail("Müşteri pasif durumda.");

            var pkg = _packages.GetCustomerPackage(req.CustomerPackageId);
            if (pkg == null || pkg.Package.CustomerId != req.CustomerId) return ScheduleCheckResult.Fail("Paket bulunamadı.");
            if (pkg.Package.IsCancelled) return ScheduleCheckResult.Fail("Bu paket iptal edilmiş.");
            if (pkg.Package.ClassType.HasValue && pkg.Package.ClassType != req.ClassType)
                return ScheduleCheckResult.Fail($"Bu paket yalnız {Ad(pkg.Package.ClassType.Value)} için geçerli.");
            if (!Enum.IsDefined(typeof(ClassType), req.ClassType)) return ScheduleCheckResult.Fail("Ders türünü seçin.");
            if (req.Capacity is < 1 or > 50) return ScheduleCheckResult.Fail("Kişi sayısı 1 ile 50 arasında olmalı.");
            if (req.DurationMinutes is < 10 or > MaxDuration) return ScheduleCheckResult.Fail("Süre 10 ile 240 dakika arasında olmalı.");
            if (req.Count < 1) return ScheduleCheckResult.Fail("Kaç ders planlanacağını yazın.");
            if (req.Count > MaxLessons) return ScheduleCheckResult.Fail($"Bir seferde en fazla {MaxLessons} ders planlanabilir.");
            if (req.Count > pkg.RemainingLessons)
                return ScheduleCheckResult.Fail(pkg.RemainingLessons == 0
                    ? "Bu pakette planlanacak ders kalmadı (tüm dersler planlanmış ya da kullanılmış)."
                    : $"Bu pakette planlanabilecek {pkg.RemainingLessons} ders kaldı.");
            if (req.StartDate.Date < pkg.Package.StartDate.Date)
                return ScheduleCheckResult.Fail($"Paket {Tarih(pkg.Package.StartDate)} tarihinde başlıyor; ilk ders bundan önce olamaz.");

            var gunler = req.Days.Count > 0 ? req.Days.Distinct().ToHashSet() : new HashSet<DayOfWeek> { req.StartDate.DayOfWeek };
            var tarihler = new List<DateTime>();
            for (var d = req.StartDate.Date; tarihler.Count < req.Count && d <= pkg.Package.EndDate.Date; d = d.AddDays(1))
            {
                if (gunler.Contains(d.DayOfWeek)) tarihler.Add(d + req.Time);
            }
            if (tarihler.Count < req.Count)
                return ScheduleCheckResult.Fail($"Paketin son günü {Tarih(pkg.Package.EndDate)}; seçilen günlerle bu tarihe kadar yalnız {tarihler.Count} ders sığıyor. " +
                                                "Paketin bitiş tarihini uzatın, gün ekleyin ya da ders sayısını azaltın.");

            var items = new List<LessonPlanItem>();
            var hatalar = new List<string>();
            foreach (var t in tarihler)
            {
                var mevcut = FindJoinableSession(t, req.ClassType, req.InstructorId, req.CustomerId);
                var cakisma = FindConflicts(t, req.DurationMinutes, mevcut.HasValue ? new[] { mevcut.Value } : null, req.CustomerId);
                if (cakisma.Any(c => c.SameCustomer)) hatalar.Add(TarihSaat(t));
                items.Add(new LessonPlanItem { StartTime = t, ExistingSessionId = mevcut, Conflicts = cakisma });
            }
            if (hatalar.Count > 0)
                return ScheduleCheckResult.Fail("Müşterinin şu saatlerde zaten dersi var: " + string.Join(", ", hatalar) + ". O günleri çıkarın ya da saati değiştirin.", items);

            var cakisan = items.Count(i => i.Conflicts.Count > 0);
            return cakisan > 0
                ? ScheduleCheckResult.Confirm($"{cakisan} dersin saatinde başka ders var. Yine de eklemek istiyor musunuz?", items)
                : ScheduleCheckResult.Ok($"{items.Count} ders planlanabilir.", items);
        }

        public ScheduleCheckResult Create(LessonPlanRequest req, bool force)
        {
            var onizleme = Preview(req);
            if (!onizleme.Success && !onizleme.NeedsConfirmation) return onizleme;
            if (onizleme.NeedsConfirmation && !force) return onizleme;

            var now = StudioClock.Now;
            var note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim();
            var eklenen = 0;
            foreach (var item in onizleme.Items)
            {
                var kayit = new Reservation
                {
                    CustomerId = req.CustomerId,
                    CustomerPackageId = req.CustomerPackageId,
                    Status = ReservationStatus.Reserved,
                    DeductsLesson = true,
                    CreatedAt = now
                };
                if (item.ExistingSessionId.HasValue)
                {
                    kayit.ClassSessionId = item.ExistingSessionId.Value;
                    _reservationDal.Add(kayit);
                }
                else
                {
                    // Repository yalnız kök kaydı ekliyor (alt koleksiyonu değil): önce ders, sonra kayıt
                    var ders = new ClassSession
                    {
                        ClassType = req.ClassType,
                        InstructorId = req.InstructorId,
                        StartTime = item.StartTime,
                        DurationMinutes = req.DurationMinutes,
                        Capacity = req.Capacity,
                        IsPrivate = req.IsPrivate,
                        Note = note,
                        CreatedAt = now
                    };
                    _sessionDal.Add(ders);
                    kayit.ClassSessionId = ders.id;
                    _reservationDal.Add(kayit);
                }
                eklenen++;
            }

            var ilk = onizleme.Items.First().StartTime;
            var son = onizleme.Items.Last().StartTime;
            return ScheduleCheckResult.Ok(eklenen == 1
                ? $"1 ders planlandı: {TarihSaat(ilk)}."
                : $"{eklenen} ders planlandı ({TarihSaat(ilk)} - {TarihSaat(son)}).", onizleme.Items);
        }

        public ScheduleCheckResult MoveReservation(int reservationId, DateTime newStart, bool force)
        {
            var r = _reservationDal.Get(x => x.id == reservationId);
            if (r == null) return ScheduleCheckResult.Fail("Kayıt bulunamadı.");
            if (r.Status == ReservationStatus.Cancelled) return ScheduleCheckResult.Fail("İptal edilmiş kayıt taşınamaz.");
            if (r.Status != ReservationStatus.Reserved) return ScheduleCheckResult.Fail("Yoklaması alınmış ders taşınamaz; önce yoklamayı geri alın.");

            var ders = _sessionDal.Get(x => x.id == r.ClassSessionId);
            if (ders == null || ders.IsCancelled) return ScheduleCheckResult.Fail("Ders bulunamadı veya iptal edilmiş.");
            if (ders.StartTime == newStart) return ScheduleCheckResult.Fail("Yeni tarih ve saat eskisiyle aynı.");

            if (r.CustomerPackageId.HasValue)
            {
                var pkg = _packages.GetCustomerPackage(r.CustomerPackageId.Value);
                if (pkg != null && (newStart.Date < pkg.Package.StartDate.Date || newStart.Date > pkg.Package.EndDate.Date))
                    return ScheduleCheckResult.Fail($"Yeni tarih paketin geçerlilik süresi dışında ({Tarih(pkg.Package.StartDate)} - {Tarih(pkg.Package.EndDate)}). Gerekirse önce paketin bitişini uzatın.");
            }

            var digerKisi = _reservationDal.Query()
                .Count(x => x.ClassSessionId == ders.id && x.id != r.id && x.Status != ReservationStatus.Cancelled);

            // 1) Özel derste yalnız bu müşteri varsa dersin kendisi taşınır
            if (ders.IsPrivate && digerKisi == 0)
            {
                var cakisma = FindConflicts(newStart, ders.DurationMinutes, new[] { ders.id }, r.CustomerId);
                var item = new LessonPlanItem { StartTime = newStart, Conflicts = cakisma };
                if (cakisma.Any(c => c.SameCustomer)) return ScheduleCheckResult.Fail($"Müşterinin {TarihSaat(newStart)} saatinde zaten dersi var.", new() { item });
                if (cakisma.Count > 0 && !force) return ScheduleCheckResult.Confirm("Bu saatte başka ders var. Yine de taşımak istiyor musunuz?", new() { item });

                var eski = ders.StartTime;
                ders.StartTime = newStart;
                _sessionDal.Update(ders);
                return ScheduleCheckResult.Ok($"Ders {TarihSaat(eski)} → {TarihSaat(newStart)} taşındı.", new() { item });
            }

            // 2) Derste başkaları da var (ya da sitede açık ders): müşteri yeni saatteki uygun derse ya da yeni özel derse geçer
            var hedef = FindJoinableSession(newStart, ders.ClassType, ders.InstructorId, r.CustomerId);
            var cak = FindConflicts(newStart, ders.DurationMinutes, hedef.HasValue ? new[] { hedef.Value } : null, r.CustomerId);
            var it = new LessonPlanItem { StartTime = newStart, ExistingSessionId = hedef, Conflicts = cak };
            if (cak.Any(c => c.SameCustomer)) return ScheduleCheckResult.Fail($"Müşterinin {TarihSaat(newStart)} saatinde zaten dersi var.", new() { it });
            if (cak.Count > 0 && !force) return ScheduleCheckResult.Confirm("Bu saatte başka ders var. Yine de taşımak istiyor musunuz?", new() { it });

            var eskiSaat = ders.StartTime;
            int hedefId;
            if (hedef.HasValue)
            {
                hedefId = hedef.Value;
            }
            else
            {
                var yeni = new ClassSession
                {
                    ClassType = ders.ClassType,
                    InstructorId = ders.InstructorId,
                    StartTime = newStart,
                    DurationMinutes = ders.DurationMinutes,
                    Capacity = ders.IsPrivate ? ders.Capacity : 1,
                    IsPrivate = true,
                    Note = ders.IsPrivate ? ders.Note : null,
                    CreatedAt = StudioClock.Now
                };
                _sessionDal.Add(yeni);
                hedefId = yeni.id;
            }
            r.ClassSessionId = hedefId;
            _reservationDal.Update(r);
            return ScheduleCheckResult.Ok($"Ders {TarihSaat(eskiSaat)} → {TarihSaat(newStart)} taşındı.", new() { it });
        }

        public Dictionary<int, List<PackageLesson>> GetPackageLessons(IEnumerable<int> customerPackageIds)
        {
            var ids = customerPackageIds.Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<int, List<PackageLesson>>();

            var liste = _reservationDal.Query()
                .Where(r => r.CustomerPackageId != null && ids.Contains(r.CustomerPackageId.Value)
                            && (r.Status != ReservationStatus.Cancelled || r.DeductsLesson))
                .Select(r => new PackageLesson
                {
                    ReservationId = r.id,
                    CustomerPackageId = r.CustomerPackageId!.Value,
                    ClassSessionId = r.ClassSessionId,
                    StartTime = r.ClassSession!.StartTime,
                    DurationMinutes = r.ClassSession.DurationMinutes,
                    ClassType = r.ClassSession.ClassType,
                    InstructorId = r.ClassSession.InstructorId,
                    InstructorName = r.ClassSession.Instructor != null ? r.ClassSession.Instructor.FullName : null,
                    Status = r.Status,
                    DeductsLesson = r.DeductsLesson
                })
                .ToList();

            var sonuc = new Dictionary<int, List<PackageLesson>>();
            foreach (var g in liste.GroupBy(x => x.CustomerPackageId))
            {
                var sirali = g.OrderBy(x => x.StartTime).ThenBy(x => x.ReservationId).ToList();
                for (var i = 0; i < sirali.Count; i++) sirali[i].Number = i + 1;
                sonuc[g.Key] = sirali;
            }
            return sonuc;
        }

        public (int? SessionInstructorId, int? CustomerInstructorId, int CustomerId)? GetReservationOwners(int reservationId)
        {
            var o = _reservationDal.Query()
                .Where(r => r.id == reservationId)
                .Select(r => new { SessionInstructorId = r.ClassSession!.InstructorId, CustomerInstructorId = r.Customer!.InstructorId, r.CustomerId })
                .FirstOrDefault();
            return o == null ? null : (o.SessionInstructorId, o.CustomerInstructorId, o.CustomerId);
        }

        /// <summary>Aynı saatte, aynı tür ve eğitmenle, boş yeri olan ve müşterinin hiç kaydı (iptal dahil) olmayan ders.</summary>
        private int? FindJoinableSession(DateTime start, ClassType type, int? instructorId, int customerId)
        {
            return _sessionDal.Query()
                .Where(s => !s.IsCancelled && s.StartTime == start && s.ClassType == type && s.InstructorId == instructorId
                            && s.Reservations.Count(r => r.Status != ReservationStatus.Cancelled) < s.Capacity
                            && !s.Reservations.Any(r => r.CustomerId == customerId))
                .OrderBy(s => s.id)
                .Select(s => (int?)s.id)
                .FirstOrDefault();
        }

        private void ApplyDefaults(LessonPlanRequest req)
        {
            if (req.DurationMinutes <= 0) req.DurationMinutes = _settings.GetInt(StudioSettingKeys.DefaultDurationMinutes, 50);
            if (req.Capacity <= 0) req.Capacity = req.ClassType == ClassType.KisiselAntrenman ? 1 : _settings.GetInt(StudioSettingKeys.DefaultCapacity, 3);
        }

        private static string Ad(ClassType t) => t switch
        {
            ClassType.AletliPilates => "Aletli Pilates",
            ClassType.MatPilates => "Mat Pilates",
            ClassType.GrupPilates => "Grup Pilates",
            ClassType.FonksiyonelEgzersiz => "Fonksiyonel Egzersiz",
            ClassType.KisiselAntrenman => "Kişisel Antrenman",
            _ => t.ToString()
        };

        private static string Tarih(DateTime d) => d.ToString("dd.MM.yyyy", Tr);
        private static string TarihSaat(DateTime d) => d.ToString("dd.MM.yyyy ddd HH:mm", Tr);
    }
}
