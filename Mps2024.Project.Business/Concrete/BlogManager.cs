using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Content;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class BlogManager : IBlogService
    {
        private readonly IBlogPostDal _posts;
        private readonly IBlogCategoryDal _categories;

        public BlogManager(IBlogPostDal posts, IBlogCategoryDal categories)
        {
            _posts = posts;
            _categories = categories;
        }

        public Task<List<BlogPost>> GetPanelListAsync() => _posts.GetPanelListAsync();

        public BlogPost? GetById(int id) => _posts.GetById(x => x.id == id);

        private static string? Bosa(string? s, int max)
        {
            var t = s?.Trim();
            if (string.IsNullOrEmpty(t)) return null;
            return t.Length > max ? t[..max] : t;
        }

        /// <summary>Adres başka bir yazıda kullanılıyorsa sonuna -2, -3... ekler.</summary>
        private string BenzersizAdres(string slug, int id)
        {
            var aday = slug;
            for (var n = 2; _posts.GetAllQeuryable().Any(p => p.Slug == aday && p.id != id); n++)
            {
                var ek = "-" + n;
                aday = (slug.Length + ek.Length > Slug.MaxLength ? slug[..(Slug.MaxLength - ek.Length)].TrimEnd('-') : slug) + ek;
            }
            return aday;
        }

        public OperationResult Save(BlogPost input)
        {
            var baslik = input.Title?.Trim() ?? "";
            if (baslik.Length < 3) return OperationResult.Fail("Başlık en az 3 karakter olmalı.");
            if (baslik.Length > 200) return OperationResult.Fail("Başlık en fazla 200 karakter olabilir.");

            var icerik = HtmlCleaner.Clean(input.ContentHtml);
            if (input.IsPublished && icerik.Length == 0) return OperationResult.Fail("Yayınlanacak yazının içeriği boş olamaz. Taslak olarak kaydedebilirsiniz.");

            var slug = Slug.Create(string.IsNullOrWhiteSpace(input.Slug) ? baslik : input.Slug);
            if (slug.Length == 0) return OperationResult.Fail("Adres oluşturulamadı; başlıkta harf ya da rakam olmalı.");

            if (!string.IsNullOrWhiteSpace(input.CoverImageUrl) && !SiteContentManager.GorselAdresiUygun(input.CoverImageUrl.Trim()))
                return OperationResult.Fail("Kapak görseli adresi geçersiz.");

            if (input.BlogCategoryId.HasValue && _categories.GetById(c => c.id == input.BlogCategoryId.Value) == null)
                return OperationResult.Fail("Kategori bulunamadı.");

            if (input.SeoTitle?.Trim().Length > SiteContentCatalog.SeoTitleMax)
                return OperationResult.Fail($"Arama motoru başlığı en fazla {SiteContentCatalog.SeoTitleMax} karakter olabilir.");
            if (input.SeoDescription?.Trim().Length > SiteContentCatalog.SeoDescriptionMax)
                return OperationResult.Fail($"Arama motoru açıklaması en fazla {SiteContentCatalog.SeoDescriptionMax} karakter olabilir.");
            if (input.Summary?.Trim().Length > 500) return OperationResult.Fail("Özet en fazla 500 karakter olabilir.");

            var simdi = StudioClock.Now;
            BlogPost post;
            if (input.id > 0)
            {
                var mevcut = GetById(input.id);
                if (mevcut == null) return OperationResult.Fail("Yazı bulunamadı.");
                post = mevcut;
            }
            else
            {
                post = new BlogPost { CreatedAt = simdi };
            }

            var istenenAdres = slug;
            slug = BenzersizAdres(slug, post.id);

            post.Title = baslik;
            post.Slug = slug;
            post.Summary = Bosa(input.Summary, 500);
            post.ContentHtml = icerik;
            post.CoverImageUrl = Bosa(input.CoverImageUrl, 300);
            post.CoverImageAlt = Bosa(input.CoverImageAlt, 200);
            post.BlogCategoryId = input.BlogCategoryId;
            post.IsPublished = input.IsPublished;
            // Tarih girilmediyse şimdi
            post.PublishedAt = input.PublishedAt == default ? simdi : input.PublishedAt;
            post.SeoTitle = Bosa(input.SeoTitle, SiteContentCatalog.SeoTitleMax);
            post.SeoDescription = Bosa(input.SeoDescription, SiteContentCatalog.SeoDescriptionMax);
            post.UpdatedAt = simdi;

            if (post.id > 0) _posts.Update(post); else _posts.Add(post);

            var mesaj = post.IsPublished
                ? (post.PublishedAt > simdi ? $"Yazı kaydedildi; {post.PublishedAt:dd.MM.yyyy HH:mm} itibarıyla sitede görünecek." : "Yazı kaydedildi ve sitede yayında.")
                : "Yazı taslak olarak kaydedildi (sitede görünmez).";
            if (slug != istenenAdres) mesaj += $" Bu adres başka yazıda kullanıldığı için adres \"{slug}\" yapıldı.";
            return OperationResult.Ok(mesaj, post.id);
        }

        public OperationResult Delete(int id)
        {
            var p = GetById(id);
            if (p == null) return OperationResult.Fail("Yazı bulunamadı.");
            _posts.Delete(p);
            return OperationResult.Ok($"\"{p.Title}\" silindi.");
        }

        public async Task<List<BlogCategory>> GetCategoriesAsync()
        {
            var list = await _categories.GetAll();
            return list.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToList();
        }

        public OperationResult SaveCategory(int id, string? name)
        {
            var ad = name?.Trim() ?? "";
            if (ad.Length < 2 || ad.Length > 80) return OperationResult.Fail("Kategori adı 2-80 karakter olmalı.");
            var slug = Slug.Create(ad);
            if (slug.Length == 0) return OperationResult.Fail("Kategori adında harf ya da rakam olmalı.");
            if (_categories.GetAllQeuryable().Any(c => c.Slug == slug && c.id != id)) return OperationResult.Fail("Bu adda bir kategori zaten var.");

            if (id > 0)
            {
                var c = _categories.GetById(x => x.id == id);
                if (c == null) return OperationResult.Fail("Kategori bulunamadı.");
                c.Name = ad;
                c.Slug = slug;
                _categories.Update(c);
                return OperationResult.Ok("Kategori güncellendi.", c.id);
            }
            var sira = (_categories.GetAllQeuryable().Select(x => (int?)x.SortOrder).Max() ?? 0) + 1;
            var yeni = new BlogCategory { Name = ad, Slug = slug, SortOrder = sira };
            _categories.Add(yeni);
            return OperationResult.Ok("Kategori eklendi.", yeni.id);
        }

        public OperationResult DeleteCategory(int id)
        {
            var c = _categories.GetById(x => x.id == id);
            if (c == null) return OperationResult.Fail("Kategori bulunamadı.");
            _categories.Delete(c);
            return OperationResult.Ok($"\"{c.Name}\" kategorisi silindi; yazıları kategorisiz kaldı.");
        }

        public Task<(List<BlogPost> Items, int Total)> GetPublishedPageAsync(int? categoryId, int page, int pageSize)
        {
            page = Math.Max(1, page);
            return _posts.GetPublishedAsync(StudioClock.Now, categoryId, (page - 1) * pageSize, pageSize);
        }

        public Task<BlogPost?> GetBySlugAsync(string slug, bool preview) =>
            _posts.GetBySlugAsync(slug ?? "", StudioClock.Now, onlyPublished: !preview);

        public Task<List<BlogPost>> GetRelatedAsync(BlogPost post, int take) =>
            _posts.GetRecentAsync(StudioClock.Now, post.id, post.BlogCategoryId, take);

        public bool IsVisible(BlogPost post) => post.IsPublished && post.PublishedAt <= StudioClock.Now;
    }
}
