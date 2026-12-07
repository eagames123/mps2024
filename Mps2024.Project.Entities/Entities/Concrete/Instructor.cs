using Mps2024.Core.Entities;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    /// <summary>Eğitmen. İleride eğitmen girişi gerekirse AppUserId ile bağlanır.</summary>
    public class Instructor : BaseEntity
    {
        public int? AppUserId { get; set; }
        public AppUser? AppUser { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }
}
