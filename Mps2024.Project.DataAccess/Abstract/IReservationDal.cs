using Mps2024.Core.DataAccess;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Abstract
{
    public interface IReservationDal : IEntityRepository<Reservation>
    {
        /// <summary>Müşterinin rezervasyonları; ders ve paket bilgisiyle, yeniden eskiye.</summary>
        Task<List<Reservation>> GetByCustomerWithSessionAsync(int customerId);
    }
}
