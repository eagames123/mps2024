using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class GalleryManager : IGalleryService
    {
        private readonly IGalleryImageDal _dal;

        public GalleryManager(IGalleryImageDal dal)
        {
            _dal = dal;
        }

        public async Task<List<GalleryImage>> GetAllAsync(bool onlyActive)
        {
            var list = onlyActive ? await _dal.GetAll(x => x.IsActive) : await _dal.GetAll();
            return list.OrderBy(x => x.SortOrder).ThenBy(x => x.id).ToList();
        }

        public GalleryImage? GetById(int id) => _dal.GetById(x => x.id == id);

        private static string? AltHazirla(string? alt)
        {
            var a = alt?.Trim();
            if (string.IsNullOrEmpty(a)) return null;
            return a.Length > 200 ? a[..200] : a;
        }

        public OperationResult Add(string url, string? alt)
        {
            if (!SiteContentManager.GorselAdresiUygun(url)) return OperationResult.Fail("Geçersiz görsel adresi.");
            var son = _dal.GetAllQeuryable().Select(x => (int?)x.SortOrder).Max() ?? 0;
            var g = new GalleryImage { Url = url, Alt = AltHazirla(alt), SortOrder = son + 1, IsActive = true, CreatedAt = StudioClock.Now };
            _dal.Add(g);
            return OperationResult.Ok("Fotoğraf eklendi.", g.id);
        }

        public OperationResult Update(int id, string? alt, bool isWide, bool isActive)
        {
            var g = GetById(id);
            if (g == null) return OperationResult.Fail("Fotoğraf bulunamadı.");
            g.Alt = AltHazirla(alt);
            g.IsWide = isWide;
            g.IsActive = isActive;
            _dal.Update(g);
            return OperationResult.Ok("Fotoğraf güncellendi.", id);
        }

        public async Task<OperationResult> MoveAsync(int id, int direction)
        {
            var list = await GetAllAsync(false);
            var i = list.FindIndex(x => x.id == id);
            if (i < 0) return OperationResult.Fail("Fotoğraf bulunamadı.");
            var j = i + Math.Sign(direction);
            if (j < 0 || j >= list.Count) return OperationResult.Ok("Fotoğraf zaten en başta / en sonda.", id);
            (list[i], list[j]) = (list[j], list[i]);
            // Sıra numaraları 1, 2, 3... olarak yeniden yazılır
            for (var k = 0; k < list.Count; k++)
            {
                if (list[k].SortOrder != k + 1)
                {
                    list[k].SortOrder = k + 1;
                    _dal.Update(list[k]);
                }
            }
            return OperationResult.Ok("Sıra değişti.", id);
        }

        public OperationResult Delete(int id)
        {
            var g = GetById(id);
            if (g == null) return OperationResult.Fail("Fotoğraf bulunamadı.");
            _dal.Delete(g);
            return OperationResult.Ok("Fotoğraf silindi.", id);
        }
    }
}
