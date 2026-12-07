using Microsoft.EntityFrameworkCore;
using Mps2024.Core.DataAccess.EntityFramework;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete.EntityFramework
{
    public class EfReservationDal : EfEntityRepositoryBase<Reservation, DemoContext>, IReservationDal
    {
        public EfReservationDal(DemoContext context) : base(context)
        {
        }

        public async Task<List<Reservation>> GetByCustomerWithSessionAsync(int customerId)
        {
            return await Context.Reservations.AsNoTracking()
                .Include(r => r.ClassSession).ThenInclude(s => s!.Instructor)
                .Include(r => r.CustomerPackage)
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.ClassSession!.StartTime)
                .ToListAsync();
        }
    }
}
