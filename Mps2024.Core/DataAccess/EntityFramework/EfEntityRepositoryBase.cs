using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mps2024.Core.Entities;

namespace Mps2024.Core.DataAccess.EntityFramework
{
    /// <summary>
    /// Tüm tablolar için ortak veri erişim sınıfı.
    /// DbContext dışarıdan (Program.cs üzerinden) verilir, bağlantı bilgisi burada bilinmez.
    /// Aynı istek içindeki tüm DAL'lar aynı DbContext'i paylaşır (scoped).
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

        public IQueryable<TEntity> Query()
        {
            return Context.Set<TEntity>().AsNoTracking();
        }

        public async Task<List<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> filter)
        {
            return await Context.Set<TEntity>().AsNoTracking().Where(filter).ToListAsync();
        }

        public async Task<List<TEntity>> GetAllAsync()
        {
            return await Context.Set<TEntity>().AsNoTracking().OrderByDescending(x => x.id).ToListAsync();
        }

        public async Task<TEntity?> GetAsync(Expression<Func<TEntity, bool>> filter)
        {
            return await Context.Set<TEntity>().SingleOrDefaultAsync(filter);
        }

        public TEntity? Get(Expression<Func<TEntity, bool>> filter)
        {
            return Context.Set<TEntity>().SingleOrDefault(filter);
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
