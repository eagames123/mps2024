using System.Linq.Expressions;
using Mps2024.Core.Entities;

namespace Mps2024.Core.DataAccess
{
    /// <summary>
    /// Tüm tablolar için ortak veri erişimi.
    /// Okuma: Query (takipsiz, sorgu yazmak için), GetAllAsync, GetAsync / Get (takipli: değiştirip Update ile kaydetmek için).
    /// Yazma: Add / Update / Delete her çağrıda hemen kaydeder (SaveChanges).
    /// </summary>
    public interface IEntityRepository<T> where T : BaseEntity, new()
    {
        /// <summary>Takipsiz (AsNoTracking) sorgu başlangıcı; yalnız okumak için.</summary>
        IQueryable<T> Query();
        Task<List<T>> GetAllAsync(Expression<Func<T, bool>> filter);
        /// <summary>Tümü, yeniden eskiye (id azalan).</summary>
        Task<List<T>> GetAllAsync();

        /// <summary>Filtreye uyan tek kayıt (takipli) ya da null.</summary>
        Task<T?> GetAsync(Expression<Func<T, bool>> filter);
        /// <summary>Filtreye uyan tek kayıt (takipli) ya da null.</summary>
        T? Get(Expression<Func<T, bool>> filter);

        int Add(T entity);
        void Update(T entity);
        int Delete(T entity);
    }
}
