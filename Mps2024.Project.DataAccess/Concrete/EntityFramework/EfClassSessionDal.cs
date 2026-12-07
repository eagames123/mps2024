using Microsoft.EntityFrameworkCore;
using Mps2024.Core.DataAccess.EntityFramework;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete.EntityFramework
{
    public class EfClassSessionDal : EfEntityRepositoryBase<ClassSession, DemoContext>, IClassSessionDal
    {
        public EfClassSessionDal(DemoContext context) : base(context)
        {
        }

        public async Task<List<ClassSession>> GetWithReservationsAsync(DateTime from, DateTime to)
        {
            return await Context.ClassSessions.AsNoTracking()
                .Include(s => s.Instructor)
                .Include(s => s.Reservations).ThenInclude(r => r.Customer)
                .Where(s => s.StartTime >= from && s.StartTime < to)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }
    }
}
