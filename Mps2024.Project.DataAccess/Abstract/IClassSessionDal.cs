using Mps2024.Core.DataAccess;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Abstract
{
    public interface IClassSessionDal : IEntityRepository<ClassSession>
    {
        /// <summary>Tarih aralığındaki seanslar; eğitmen ve rezervasyonlar (müşteri adlarıyla) birlikte.</summary>
        Task<List<ClassSession>> GetWithReservationsAsync(DateTime from, DateTime to);
    }
}
