using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Business;
using Mps2024.Project.Business.Concrete;
using Mps2024.Project.DataAccess.Concrete;
using Mps2024.Project.DataAccess.Concrete.EntityFramework;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Tests.Infrastructure
{
    /// <summary>
    /// Her test için ayrı, bellek içi bir veritabanı.
    /// Veriler ayrı bir DemoContext ile eklenir; manager'lar kendi (yeni) context'leriyle çalışır,
    /// böylece uygulamadaki "istek başına bir DbContext" düzeni taklit edilir.
    /// </summary>
    public sealed class TestDb : IDisposable
    {
        private readonly DbContextOptions<DemoContext> _options;
        private int _phoneCounter;

        public TestDb()
        {
            _options = new DbContextOptionsBuilder<DemoContext>()
                .UseInMemoryDatabase("mps2024-tests-" + Guid.NewGuid())
                .Options;
        }

        public DemoContext NewContext() => new(_options);

        /// <summary>Yarından itibaren gün sayısı + saat (stüdyo saatiyle).</summary>
        public static DateTime Day(int daysFromToday, int hour = 10) => StudioClock.Today.AddDays(daysFromToday).AddHours(hour);

        // --- Manager'lar ---

        public PackageManager Packages(DemoContext ctx) =>
            new(new EfPackageDefinitionDal(ctx), new EfCustomerPackageDal(ctx), new EfReservationDal(ctx), new EfCustomerDal(ctx));

        public ReservationManager Reservations(DemoContext ctx) =>
            new(new EfReservationDal(ctx), new EfClassSessionDal(ctx), new EfCustomerDal(ctx), Packages(ctx), new StudioSettingManager(new EfStudioSettingDal(ctx)));

        /// <summary>Stüdyo ayarını (ör. StudioSettingKeys.CustomerSelfCancel) veritabanına yazar.</summary>
        public void SetSetting(string key, bool value)
        {
            using var ctx = NewContext();
            new StudioSettingManager(new EfStudioSettingDal(ctx)).Set(key, value ? "true" : "false");
        }

        public PackageManager Packages() => Packages(NewContext());
        public ReservationManager Reservations() => Reservations(NewContext());

        // --- Veri ekleme yardımcıları ---

        public Customer AddCustomer(bool isActive = true, string name = "Test Müşteri")
        {
            var c = new Customer
            {
                FullName = name,
                Phone = "0555" + (++_phoneCounter).ToString("D7"),
                IsActive = isActive,
                CreatedAt = StudioClock.Now
            };
            return Save(c);
        }

        public ClassSession AddSession(DateTime start, ClassType type = ClassType.AletliPilates, int capacity = 3,
            bool isPrivate = false, bool showAsFull = false, bool isCancelled = false)
        {
            return Save(new ClassSession
            {
                StartTime = start,
                ClassType = type,
                Capacity = capacity,
                IsPrivate = isPrivate,
                ShowAsFull = showAsFull,
                IsCancelled = isCancelled,
                CreatedAt = StudioClock.Now
            });
        }

        public PackageDefinition AddDefinition(int lessonCount = 8, int validityDays = 30, ClassType? type = null,
            bool isActive = true, string name = "8 Ders")
        {
            return Save(new PackageDefinition
            {
                Name = name,
                LessonCount = lessonCount,
                ValidityDays = validityDays,
                ClassType = type,
                IsActive = isActive
            });
        }

        /// <summary>Varsayılan: dün başlamış, 30 gün sonra biten, 8 derslik, her türde geçerli paket.</summary>
        public CustomerPackage AddPackage(int customerId, int totalLessons = 8, ClassType? type = null,
            DateTime? start = null, DateTime? end = null, bool isCancelled = false)
        {
            return Save(new CustomerPackage
            {
                CustomerId = customerId,
                Name = $"{totalLessons} Ders",
                TotalLessons = totalLessons,
                ClassType = type,
                StartDate = (start ?? StudioClock.Today.AddDays(-1)).Date,
                EndDate = (end ?? StudioClock.Today.AddDays(30)).Date,
                IsCancelled = isCancelled,
                CreatedAt = StudioClock.Now
            });
        }

        public Reservation AddReservation(int sessionId, int customerId, int? packageId,
            ReservationStatus status = ReservationStatus.Reserved, bool? deducts = null)
        {
            return Save(new Reservation
            {
                ClassSessionId = sessionId,
                CustomerId = customerId,
                CustomerPackageId = packageId,
                Status = status,
                DeductsLesson = deducts ?? packageId != null,
                CreatedAt = StudioClock.Now
            });
        }

        /// <summary>Kayıt için yeni bir context'ten güncel hali okur.</summary>
        public Reservation? FindReservation(int id)
        {
            using var ctx = NewContext();
            return ctx.Reservations.AsNoTracking().SingleOrDefault(r => r.id == id);
        }

        public List<Reservation> AllReservations()
        {
            using var ctx = NewContext();
            return ctx.Reservations.AsNoTracking().ToList();
        }

        private T Save<T>(T entity) where T : class
        {
            using var ctx = NewContext();
            ctx.Add(entity);
            ctx.SaveChanges();
            return entity;
        }

        public void Dispose()
        {
            using var ctx = NewContext();
            ctx.Database.EnsureDeleted();
        }
    }
}
