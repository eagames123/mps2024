using System.Linq.Expressions;
using Mps2024.Core.Entities;

namespace Mps2024.Core.DataAccess
{
    public interface IEntityRepository<T> where T : BaseEntity, new()
    {
        Task<List<T>> GetAll(Expression<Func<T, bool>> filter);
        Task<List<T>> GetAll();
        int Count(T entity);
        IQueryable<T> GetAllQeuryable();
        T Get(Expression<Func<T, bool>> filter);
        int Add(T entity);
        void Update(T entity);
        void Delete(T entity);
    }
}
