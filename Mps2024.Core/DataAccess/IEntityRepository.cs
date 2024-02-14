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
        Task<T?> Get(Expression<Func<T, bool>> filter);
        T? GetByIdNoAsync(Expression<Func<T, bool>> filter);
        int Add(T entity);
        void Update(T entity);
        int Delete(T entity);
    }
}
