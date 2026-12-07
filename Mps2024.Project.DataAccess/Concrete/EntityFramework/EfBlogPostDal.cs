using Microsoft.EntityFrameworkCore;
using Mps2024.Core.DataAccess.EntityFramework;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete.EntityFramework
{
    public class EfBlogPostDal : EfEntityRepositoryBase<BlogPost, DemoContext>, IBlogPostDal
    {
        public EfBlogPostDal(DemoContext context) : base(context)
        {
        }

        // Listelerde uzun içerik (ContentHtml) taşınmaz
        private static IQueryable<BlogPost> Ozet(IQueryable<BlogPost> q) => q.Select(p => new BlogPost
        {
            id = p.id,
            Title = p.Title,
            Slug = p.Slug,
            Summary = p.Summary,
            CoverImageUrl = p.CoverImageUrl,
            CoverImageAlt = p.CoverImageAlt,
            BlogCategoryId = p.BlogCategoryId,
            BlogCategory = p.BlogCategory,
            IsPublished = p.IsPublished,
            PublishedAt = p.PublishedAt,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });

        private IQueryable<BlogPost> Yayinda(DateTime now) =>
            Context.BlogPosts.AsNoTracking().Where(p => p.IsPublished && p.PublishedAt <= now);

        public async Task<List<BlogPost>> GetPanelListAsync()
        {
            return await Ozet(Context.BlogPosts.AsNoTracking().OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.id)).ToListAsync();
        }

        public async Task<(List<BlogPost> Items, int Total)> GetPublishedAsync(DateTime now, int? categoryId, int skip, int take)
        {
            var q = Yayinda(now);
            if (categoryId.HasValue) q = q.Where(p => p.BlogCategoryId == categoryId.Value);
            var total = await q.CountAsync();
            var items = await Ozet(q.OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.id)).Skip(skip).Take(take).ToListAsync();
            return (items, total);
        }

        public async Task<BlogPost?> GetBySlugAsync(string slug, DateTime now, bool onlyPublished)
        {
            var q = onlyPublished ? Yayinda(now) : Context.BlogPosts.AsNoTracking();
            return await q.Include(p => p.BlogCategory).FirstOrDefaultAsync(p => p.Slug == slug);
        }

        public async Task<List<BlogPost>> GetRecentAsync(DateTime now, int excludeId, int? categoryId, int take)
        {
            var q = Yayinda(now).Where(p => p.id != excludeId);
            if (categoryId.HasValue && await q.AnyAsync(p => p.BlogCategoryId == categoryId.Value))
            {
                q = q.Where(p => p.BlogCategoryId == categoryId.Value);
            }
            return await Ozet(q.OrderByDescending(p => p.PublishedAt)).Take(take).ToListAsync();
        }
    }
}
