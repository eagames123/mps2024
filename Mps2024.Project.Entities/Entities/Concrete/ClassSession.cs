using Mps2024.Core.Entities;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>Takvimdeki tek bir ders saati (seans). Grup derslerinde varsayılan kapasite 3 kişi.</summary>
    public class ClassSession : BaseEntity
    {
        public ClassType ClassType { get; set; }

        public int? InstructorId { get; set; }
        public Instructor? Instructor { get; set; }

        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; } = 50;
        public int Capacity { get; set; } = 3;

        public string? Note { get; set; }
        public bool IsCancelled { get; set; }
        public DateTime CreatedAt { get; set; }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
