using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete
{
    public class DemoContext : IdentityDbContext<AppUser, AppRole, int>
    {
        // Bağlantı bilgisi burada tutulmaz; Program.cs içinde yapılandırmadan verilir.
        public DemoContext(DbContextOptions<DemoContext> options) : base(options)
        {
        }

        public DbSet<ContactForm> ContactForm { get; set; }

        // --- Pilates tabloları (6. adım, 7 Ara 2026) ---
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Instructor> Instructors { get; set; }
        public DbSet<PackageDefinition> PackageDefinitions { get; set; }
        public DbSet<CustomerPackage> CustomerPackages { get; set; }
        public DbSet<ClassSession> ClassSessions { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<StudioSetting> StudioSettings { get; set; }
        public DbSet<LoginCode> LoginCodes { get; set; }

        // --- İçerik yönetimi + blog (6e. adım) ---
        public DbSet<SiteContent> SiteContents { get; set; }
        public DbSet<GalleryImage> GalleryImages { get; set; }
        public DbSet<BlogCategory> BlogCategories { get; set; }
        public DbSet<BlogPost> BlogPosts { get; set; }

        // --- Bildirimler (7. adım) ---
        public DbSet<PushSubscription> PushSubscriptions { get; set; }
        public DbSet<NotificationLog> NotificationLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tabloları için gerekli; silinmemeli
            base.OnModelCreating(builder);

            builder.Entity<Customer>(b =>
            {
                b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
                b.Property(x => x.Phone).HasMaxLength(20).IsRequired();
                b.Property(x => x.Email).HasMaxLength(150);
                b.Property(x => x.Address).HasMaxLength(300);
                b.Property(x => x.WeightKg).HasPrecision(5, 1);
                b.Property(x => x.HealthNote).HasMaxLength(2000);
                b.Property(x => x.HealthConsentVersion).HasMaxLength(10);
                b.Property(x => x.HealthConsentMethod).HasMaxLength(50);
                b.Property(x => x.AdminNote).HasMaxLength(1000);
                b.Property(x => x.EmailNotifications).HasDefaultValue(true);
                // Aynı telefon / e-posta ile ikinci müşteri olamaz (üye girişi bunlarla yapılır)
                b.HasIndex(x => x.Phone).IsUnique();
                b.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
                // Bir giriş hesabı en fazla bir müşteriye bağlı olabilir
                b.HasIndex(x => x.AppUserId).IsUnique().HasFilter("[AppUserId] IS NOT NULL");
                b.HasOne(x => x.AppUser).WithMany().HasForeignKey(x => x.AppUserId).OnDelete(DeleteBehavior.SetNull);
                // Eğitmen silinmez, pasife alınır
                b.HasOne(x => x.Instructor).WithMany().HasForeignKey(x => x.InstructorId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Instructor>(b =>
            {
                b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
                b.Property(x => x.Phone).HasMaxLength(20);
                b.HasIndex(x => x.AppUserId).IsUnique().HasFilter("[AppUserId] IS NOT NULL");
                b.HasOne(x => x.AppUser).WithMany().HasForeignKey(x => x.AppUserId).OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<PackageDefinition>(b =>
            {
                b.Property(x => x.Name).HasMaxLength(100).IsRequired();
                b.Property(x => x.Price).HasPrecision(10, 2);
            });

            builder.Entity<CustomerPackage>(b =>
            {
                b.Property(x => x.Name).HasMaxLength(100).IsRequired();
                b.Property(x => x.PaidAmount).HasPrecision(10, 2);
                b.Property(x => x.Note).HasMaxLength(500);
                b.Property(x => x.StartDate).HasColumnType("date");
                b.Property(x => x.EndDate).HasColumnType("date");
                b.HasIndex(x => new { x.CustomerId, x.EndDate });
                // Silme zinciri yok: müşteri/paket silinmez, pasife alınır (geçmiş kayıtlar korunur)
                b.HasOne(x => x.Customer).WithMany(c => c.Packages).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(x => x.PackageDefinition).WithMany().HasForeignKey(x => x.PackageDefinitionId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ClassSession>(b =>
            {
                b.Property(x => x.Note).HasMaxLength(500);
                b.HasIndex(x => x.StartTime);
                b.HasOne(x => x.Instructor).WithMany().HasForeignKey(x => x.InstructorId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Reservation>(b =>
            {
                b.Property(x => x.CancelledBy).HasMaxLength(20);
                b.Property(x => x.Note).HasMaxLength(500);
                // Aynı müşteri aynı derse bir kez kayıtlı olabilir (iptal edilen kayıt yeniden açılır)
                b.HasIndex(x => new { x.ClassSessionId, x.CustomerId }).IsUnique();
                b.HasIndex(x => x.CustomerPackageId);
                b.HasOne(x => x.ClassSession).WithMany(s => s.Reservations).HasForeignKey(x => x.ClassSessionId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(x => x.Customer).WithMany(c => c.Reservations).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(x => x.CustomerPackage).WithMany(p => p.Reservations).HasForeignKey(x => x.CustomerPackageId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<LoginCode>(b =>
            {
                b.Property(x => x.Token).HasMaxLength(64).IsRequired();
                b.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
                b.Property(x => x.RequestIp).HasMaxLength(45);
                b.HasIndex(x => x.Token).IsUnique();
                b.HasIndex(x => new { x.CustomerId, x.CreatedAt });
                b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<PushSubscription>(b =>
            {
                b.Property(x => x.Endpoint).HasMaxLength(800).IsRequired();
                b.Property(x => x.P256dh).HasMaxLength(200).IsRequired();
                b.Property(x => x.Auth).HasMaxLength(100).IsRequired();
                b.Property(x => x.UserAgent).HasMaxLength(300);
                b.HasIndex(x => x.Endpoint).IsUnique();
                b.HasIndex(x => x.AppUserId);
                b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.AppUserId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<NotificationLog>(b =>
            {
                b.Property(x => x.Key).HasMaxLength(100).IsRequired();
                b.HasIndex(x => x.Key).IsUnique();
                b.HasIndex(x => x.CreatedAt);
            });

            builder.Entity<SiteContent>(b =>
            {
                b.Property(x => x.Key).HasMaxLength(100).IsRequired();
                b.Property(x => x.Value).IsRequired();
                b.HasIndex(x => x.Key).IsUnique();
            });

            builder.Entity<GalleryImage>(b =>
            {
                b.Property(x => x.Url).HasMaxLength(300).IsRequired();
                b.Property(x => x.Alt).HasMaxLength(200);
                b.HasIndex(x => x.SortOrder);
                // Eski galerideki fotoğraflar (panelden sıralanabilir, gizlenebilir, silinebilir)
                var t = new DateTime(2026, 12, 7);
                b.HasData(
                    new GalleryImage { id = 1, Url = "/assets/images/banner-1.jpg", Alt = "Stüdyoda Cadillac pilates aleti", SortOrder = 1, IsWide = true, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 2, Url = "/assets/images/feature-image.jpg", Alt = "Fonksiyonel egzersiz", SortOrder = 2, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 3, Url = "/assets/images/product_01.jpg", Alt = "Aletli pilates", SortOrder = 3, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 4, Url = "/assets/images/product_02.jpg", Alt = "Mat pilates", SortOrder = 4, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 5, Url = "/assets/images/product_03.jpg", Alt = "Fonksiyonel egzersiz", SortOrder = 5, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 6, Url = "/assets/images/product_04.jpg", Alt = "Grup pilates", SortOrder = 6, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 7, Url = "/assets/images/banner-2.jpg", Alt = "Stüdyonun Tophanelioğlu Caddesi cephesi", SortOrder = 7, IsWide = true, IsActive = true, CreatedAt = t },
                    new GalleryImage { id = 8, Url = "/assets/images/product_05.jpg", Alt = "Kişisel antrenman", SortOrder = 8, IsActive = true, CreatedAt = t }
                );
            });

            builder.Entity<BlogCategory>(b =>
            {
                b.Property(x => x.Name).HasMaxLength(80).IsRequired();
                b.Property(x => x.Slug).HasMaxLength(100).IsRequired();
                b.HasIndex(x => x.Slug).IsUnique();
            });

            builder.Entity<BlogPost>(b =>
            {
                b.Property(x => x.Title).HasMaxLength(200).IsRequired();
                b.Property(x => x.Slug).HasMaxLength(200).IsRequired();
                b.Property(x => x.Summary).HasMaxLength(500);
                b.Property(x => x.ContentHtml).IsRequired();
                b.Property(x => x.CoverImageUrl).HasMaxLength(300);
                b.Property(x => x.CoverImageAlt).HasMaxLength(200);
                b.Property(x => x.SeoTitle).HasMaxLength(70);
                b.Property(x => x.SeoDescription).HasMaxLength(200);
                b.HasIndex(x => x.Slug).IsUnique();
                b.HasIndex(x => new { x.IsPublished, x.PublishedAt });
                // Kategori silinirse yazılar kategorisiz kalır
                b.HasOne(x => x.BlogCategory).WithMany().HasForeignKey(x => x.BlogCategoryId).OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<StudioSetting>(b =>
            {
                b.Property(x => x.Key).HasMaxLength(100).IsRequired();
                b.Property(x => x.Value).HasMaxLength(1000).IsRequired();
                b.Property(x => x.Description).HasMaxLength(300);
                b.HasIndex(x => x.Key).IsUnique();
                // Varsayılan ayarlar (panelden değiştirilebilir)
                b.HasData(
                    new StudioSetting { id = 1, Key = StudioSettingKeys.DefaultCapacity, Value = "3", Description = "Yeni ders için varsayılan kişi sayısı" },
                    new StudioSetting { id = 2, Key = StudioSettingKeys.DefaultDurationMinutes, Value = "50", Description = "Yeni ders için varsayılan süre (dakika)" },
                    new StudioSetting { id = 3, Key = StudioSettingKeys.CustomerSelfBooking, Value = "true", Description = "Müşteri panelden kendisi ders ayırtabilir" },
                    new StudioSetting { id = 4, Key = StudioSettingKeys.CustomerSelfCancel, Value = "false", Description = "Müşteri panelden kendisi iptal edebilir (paketten düşüp düşmeyeceğine yönetici karar verir)" },
                    new StudioSetting { id = 5, Key = StudioSettingKeys.HealthConsentVersion, Value = "1", Description = "Geçerli açık rıza metni sürümü" },
                    new StudioSetting { id = 6, Key = StudioSettingKeys.LegalTitle, Value = "Marvel Pilates Studio", Description = "Veri sorumlusu unvanı (şahıs adı veya şirket unvanı)" },
                    new StudioSetting { id = 7, Key = StudioSettingKeys.LegalTaxInfo, Value = "", Description = "Vergi dairesi ve numarası (boşsa gösterilmez)" },
                    new StudioSetting { id = 8, Key = StudioSettingKeys.LegalAddress, Value = "Barbaros Mah., Tophanelioğlu Cad., Sırma Perde Sok., Özyurt Sitesi, A Blok, Daire 2, Altunizade, Üsküdar / İstanbul", Description = "Resmi adres" },
                    new StudioSetting { id = 9, Key = StudioSettingKeys.LegalPhone, Value = "0216 325 97 00", Description = "Telefon" },
                    new StudioSetting { id = 10, Key = StudioSettingKeys.LegalEmail, Value = "info@marvelpilatesstudio.com", Description = "KVKK başvuruları için e-posta" },
                    new StudioSetting { id = 11, Key = StudioSettingKeys.SiteScheduleVisible, Value = "false", Description = "Sitede ders programı gösterilsin (Hayır ise yalnız İçerik > Ders programı > \"Program kapalıyken yazı\" görünür; o da boşsa sayfa ve menü bağlantısı gizlenir)" },
                    new StudioSetting { id = 12, Key = StudioSettingKeys.PackageWarnRemaining, Value = "2", Description = "Paketinde kaç ders kalınca müşteriye yenileme bildirimi gitsin (2 yazılırsa 2 ve 1 ders kalınca ayrı ayrı gider)" },
                    new StudioSetting { id = 13, Key = StudioSettingKeys.ReminderHoursBefore, Value = "1", Description = "Dersten kaç saat önce hatırlatma gitsin (0 = gitmesin; önceki akşam 20:00 hatırlatması ayrıca gider)" }
                );
            });
        }
    }
}
