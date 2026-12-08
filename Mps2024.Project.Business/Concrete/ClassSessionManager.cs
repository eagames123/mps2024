using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Concrete
{
    public class ClassSessionManager : IClassSessionService
    {
        private readonly IClassSessionDal _sessionDal;
        private readonly IReservationDal _reservationDal;
        private readonly IStudioSettingService _settings;

        public ClassSessionManager(IClassSessionDal sessionDal, IReservationDal reservationDal, IStudioSettingService settings)
        {
            _sessionDal = sessionDal;
            _reservationDal = reservationDal;
            _settings = settings;
        }

        public async Task<List<ClassSessionSummary>> GetSessionsAsync(DateTime from, DateTime to)
        {
            var sessions = await _sessionDal.GetWithReservationsAsync(from, to);
            return sessions.Select(s => new ClassSessionSummary
            {
                Session = s,
                ActiveReservations = s.Reservations
                    .Where(r => r.Status != ReservationStatus.Cancelled)
                    .OrderBy(r => r.Customer?.FullName)
                    .ToList()
            }).ToList();
        }

        public ClassSession? GetById(int id) => _sessionDal.Get(x => x.id == id);

        public OperationResult Add(ClassSession session)
        {
            ApplyDefaults(session);
            var hata = Validate(session);
            if (hata != null) return OperationResult.Fail(hata);

            session.id = 0;
            session.IsCancelled = false;
            session.CreatedAt = StudioClock.Now;
            _sessionDal.Add(session);
            return OperationResult.Ok($"Ders eklendi: {session.StartTime:dd.MM.yyyy HH:mm}.", session.id);
        }

        public OperationResult AddWeekly(ClassSession session, int weeks)
        {
            if (weeks is < 1 or > 52) return OperationResult.Fail("Hafta sayısı 1 ile 52 arasında olmalı.");
            ApplyDefaults(session);
            var hata = Validate(session);
            if (hata != null) return OperationResult.Fail(hata);

            var now = StudioClock.Now;
            for (var i = 0; i < weeks; i++)
            {
                _sessionDal.Add(new ClassSession
                {
                    ClassType = session.ClassType,
                    InstructorId = session.InstructorId,
                    StartTime = session.StartTime.AddDays(7 * i),
                    DurationMinutes = session.DurationMinutes,
                    Capacity = session.Capacity,
                    Note = session.Note,
                    IsPrivate = session.IsPrivate,
                    ShowAsFull = session.ShowAsFull,
                    CreatedAt = now
                });
            }
            return OperationResult.Ok($"{weeks} haftalık ders eklendi (ilk ders {session.StartTime:dd.MM.yyyy HH:mm}).");
        }

        public OperationResult Update(ClassSession session)
        {
            var existing = _sessionDal.Get(x => x.id == session.id);
            if (existing == null) return OperationResult.Fail("Ders bulunamadı.");
            if (existing.IsCancelled) return OperationResult.Fail("İptal edilmiş ders değiştirilemez.");
            ApplyDefaults(session);
            var hata = Validate(session);
            if (hata != null) return OperationResult.Fail(hata);

            var active = _reservationDal.Query()
                .Count(r => r.ClassSessionId == existing.id && r.Status != ReservationStatus.Cancelled);
            if (session.Capacity < active)
                return OperationResult.Fail($"Bu derste {active} kayıtlı kişi var; kapasite bundan az olamaz.");

            existing.ClassType = session.ClassType;
            existing.InstructorId = session.InstructorId;
            existing.StartTime = session.StartTime;
            existing.DurationMinutes = session.DurationMinutes;
            existing.Capacity = session.Capacity;
            existing.Note = string.IsNullOrWhiteSpace(session.Note) ? null : session.Note.Trim();
            existing.IsPrivate = session.IsPrivate;
            existing.ShowAsFull = session.ShowAsFull;
            _sessionDal.Update(existing);
            return OperationResult.Ok("Ders güncellendi.", existing.id);
        }

        public OperationResult Cancel(int sessionId)
        {
            var s = _sessionDal.Get(x => x.id == sessionId);
            if (s == null) return OperationResult.Fail("Ders bulunamadı.");
            if (s.IsCancelled) return OperationResult.Fail("Ders zaten iptal edilmiş.");

            var now = StudioClock.Now;
            var ids = _reservationDal.Query()
                .Where(r => r.ClassSessionId == sessionId && r.Status != ReservationStatus.Cancelled)
                .Select(r => r.id).ToList();
            foreach (var id in ids)
            {
                var r = _reservationDal.Get(x => x.id == id);
                if (r == null) continue;
                r.Status = ReservationStatus.Cancelled;
                r.DeductsLesson = false; // stüdyo iptal etti: ders paketten düşmez
                r.CancelledAt = now;
                r.CancelledBy = "Yönetici";
                r.Note = string.IsNullOrWhiteSpace(r.Note) ? "Ders stüdyo tarafından iptal edildi." : r.Note;
                // Burada kaydedilmez: GetById izlenen (tracked) kayıt döndürür; aşağıdaki tek SaveChanges hepsini birlikte yazar
            }

            // Ders ve tüm rezervasyonlar aynı DbContext'te: tek SaveChanges = tek veritabanı işlemi (yarım iptal kalmaz)
            s.IsCancelled = true;
            _sessionDal.Update(s);
            return OperationResult.Ok(ids.Count == 0
                ? "Ders iptal edildi."
                : $"Ders iptal edildi; {ids.Count} kişinin kaydı iptal edildi, paketlerinden ders düşmedi.", s.id);
        }

        private void ApplyDefaults(ClassSession s)
        {
            if (s.Capacity <= 0) s.Capacity = _settings.GetInt(StudioSettingKeys.DefaultCapacity, 3);
            if (s.DurationMinutes <= 0) s.DurationMinutes = _settings.GetInt(StudioSettingKeys.DefaultDurationMinutes, 50);
        }

        private static string? Validate(ClassSession s)
        {
            if (!Enum.IsDefined(typeof(ClassType), s.ClassType)) return "Ders türünü seçin.";
            if (s.Capacity is < 1 or > 50) return "Kapasite 1 ile 50 arasında olmalı.";
            if (s.DurationMinutes is < 10 or > 240) return "Süre 10 ile 240 dakika arasında olmalı.";
            if (s.StartTime == default) return "Ders tarihi ve saatini girin.";
            return null;
        }
    }
}
