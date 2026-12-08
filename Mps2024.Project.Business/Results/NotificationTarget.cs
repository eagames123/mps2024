using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Results
{
    /// <summary>Bir rezervasyon için bildirim gönderirken gereken bilgiler.</summary>
    public class NotificationTarget
    {
        public int ReservationId { get; init; }
        public DateTime ReservationCreatedAt { get; init; }
        public int? CustomerPackageId { get; init; }
        public bool DeductsLesson { get; init; }

        public int CustomerId { get; init; }
        public string FullName { get; init; } = string.Empty;
        public string? Email { get; init; }
        public string Phone { get; init; } = string.Empty;
        public bool EmailNotifications { get; init; }
        public int? AppUserId { get; init; }

        public int SessionId { get; init; }
        public ClassType ClassType { get; init; }
        public DateTime StartTime { get; init; }
        public int DurationMinutes { get; init; }
        public string? InstructorName { get; init; }
    }
}
