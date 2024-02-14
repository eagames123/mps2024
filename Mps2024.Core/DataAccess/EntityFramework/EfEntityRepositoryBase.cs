using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mps2024.Core.Entities;

namespace Mps2024.Core.DataAccess.EntityFramework
{
    public class EfEntityRepositoryBase<TEntity, TContext> : IEntityRepository<TEntity>

        where TEntity : BaseEntity, new() //TEntity class olmalı , IEntity türünde olmalı , newlenebilmeli.

        where TContext : DbContext, new()  //TContext DbContext türünde olmalı , newlenebilmeli 

    {
        TEntity? IEntityRepository<TEntity>.GetByIdNoAsync(Expression<Func<TEntity, bool>> filter)
        {
            using TContext context = new TContext();
            return context.Set<TEntity>().SingleOrDefault(filter);
        }

        public int Add(TEntity entity)
        {
            using (TContext context = new TContext())//using içindeki context garbage collector yardımıyla belleği hızlıca temizler.Performans için yazdık.
            {
                var addedEntity = context.Entry(entity);

                addedEntity.State = EntityState.Added;//Ekleme işlemi yapılacağını bildirdik. 

                return context.SaveChanges();//İşlemleri gerçekleştir.
            }
        }

        public int Delete(TEntity entity)
        {
            using TContext context = new TContext();
            var deletedEntity = context.Entry(entity);
            deletedEntity.State = EntityState.Deleted;
            int result = context.SaveChanges();
            return result == 1 ? 1 : 0;
        }

        public async Task<TEntity?> Get(Expression<Func<TEntity, bool>> filter)
        {
            await using TContext context = new TContext();
            return await context.Set<TEntity>().SingleOrDefaultAsync(filter);
        }

        public async Task<List<TEntity>> GetAll(Expression<Func<TEntity, bool>> filter)
        {
            using (TContext context = new TContext())
            {
                //filter boş mu     EVET ise bütün datayı döndür           HAYIR ise filtreyi uygula 
                //NULL değerler var ise db de C# 8 den sonra Null geçilebilir diye belirtmek gerek yoksa
                //DefaultIfEmpty yazarak Null gelen veri hatasını geçiyoruz.
                return await context.Set<TEntity>().Where(filter).DefaultIfEmpty().ToListAsync();
            }
        }

        public async Task<List<TEntity>> GetAll()
        {
            using (TContext context = new TContext())
            {
                //asnotracking ram e yazma ben burada ıslem yapmıcam demek 
                //sadece okuyor degısıklıklerı takıp etmıyor
                return await context.Set<TEntity>().DefaultIfEmpty().AsNoTracking().OrderByDescending(x => x.id).ToListAsync();
            }
        }

        public int Count(TEntity entity)
        {
            using (TContext context = new TContext())
            {
                return context.Set<TEntity>().Count();
            }
        }

        public IQueryable<TEntity> GetAllQeuryable()
        {
            using (TContext context = new TContext())
            {
                //işlem yapılmayacak data larda asqueryable kullanacagız
                return context.Set<TEntity>().AsQueryable();
            }
        }

        public void Update(TEntity entity)
        {
            using (TContext context = new TContext())
            {
                var updatedEntity = context.Entry(entity);

                updatedEntity.State = EntityState.Modified;

                context.SaveChanges();
            }
        }

    }
}
