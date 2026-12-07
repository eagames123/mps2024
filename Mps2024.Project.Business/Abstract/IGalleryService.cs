using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IGalleryService
    {
        /// <summary>Sıraya göre fotoğraflar.</summary>
        Task<List<GalleryImage>> GetAllAsync(bool onlyActive);
        GalleryImage? GetById(int id);
        /// <summary>Yeni fotoğraf listenin sonuna eklenir.</summary>
        OperationResult Add(string url, string? alt);
        OperationResult Update(int id, string? alt, bool isWide, bool isActive);
        /// <summary>direction: -1 yukarı (öne), +1 aşağı (sona doğru).</summary>
        Task<OperationResult> MoveAsync(int id, int direction);
        OperationResult Delete(int id);
    }
}
