using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mps2024.Core.Entities;

namespace Mps2024.Core.DataAccess.EntityFramework
{
    /// <summary>
    /// Tüm tablolar için ortak veri erişim sınıfı.
    /// DbContext dışarıdan (Program.cs üzerinden) verilir, bağlantı bilgisi burada bilinmez.
    /// </summary>
    public class EfEntityRepositoryBase<TEntity, TContext> : IEntityRepository<TEntity>
        where TEntity : BaseEntity, new()
        where TContext : DbContext
    {
        protected readonly TContext Context;

        public EfEntityRepositoryBase(TContext context)
        {
            Context = context;
        }

        public TEntity? GetById(Expression<Func<TEntity, bool>> filter)
        {
            return Context.Set<TEntity>().SingleOrDefault(filter);
        }

        public async Task<TEntity?> GetAsync(Expression<Func<TEntity, bool>> filter)
        {
            return await Context.Set<TEntity>().SingleOrDefaultAsync(filter);
        }

        public async Task<List<TEntity>> GetAll(Expression<Func<TEntity, bool>> filter)
        {
            return await Context.Set<TEntity>().AsNoTracking().Where(filter).ToListAsync();
        }

        public async Task<List<TEntity>> GetAll()
        {
            // AsNoTracking: sadece okuma, değişiklik takibi yapılmaz (daha hızlı).
            return await Context.Set<TEntity>().AsNoTracking().OrderByDescending(x => x.id).ToListAsync();
        }

        public int Count(TEntity entity)
        {
            return Context.Set<TEntity>().Count();
        }

        public IQueryable<TEntity> GetAllQeuryable()
        {
            return Context.Set<TEntity>().AsNoTracking();
        }

        public int Add(TEntity entity)
        {
            Context.Entry(entity).State = EntityState.Added;
            return Context.SaveChanges();
        }

        public void Update(TEntity entity)
        {
            Context.Entry(entity).State = EntityState.Modified;
            Context.SaveChanges();
        }

        public int Delete(TEntity entity)
        {
            Context.Entry(entity).State = EntityState.Deleted;
            return Context.SaveChanges() == 1 ? 1 : 0;
        }
    }
}
