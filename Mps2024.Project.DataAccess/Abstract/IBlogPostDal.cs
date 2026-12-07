using Mps2024.Core.DataAccess;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Abstract
{
    public interface IBlogPostDal : IEntityRepository<BlogPost>
    {
        /// <summary>Panel listesi: tüm yazılar kategorisiyle, en yeni önce (içerik alanı boş gelir).</summary>
        Task<List<BlogPost>> GetPanelListAsync();

        /// <summary>Sitede görünen yazılar (yayında + tarihi gelmiş), sayfalı. İçerik alanı boş gelir.</summary>
        Task<(List<BlogPost> Items, int Total)> GetPublishedAsync(DateTime now, int? categoryId, int skip, int take);

        /// <summary>Adresiyle yazı (kategorisiyle). onlyPublished=true ise yalnız yayındaki.</summary>
        Task<BlogPost?> GetBySlugAsync(string slug, DateTime now, bool onlyPublished);

        /// <summary>Aynı kategoriden (yoksa genel) son yayınlanan yazılar.</summary>
        Task<List<BlogPost>> GetRecentAsync(DateTime now, int excludeId, int? categoryId, int take);
    }
}
