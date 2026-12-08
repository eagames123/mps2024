using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IInstructorService
    {
        Task<List<Instructor>> GetAllAsync(bool onlyActive = false);
        Instructor? GetById(int id);
        /// <summary>Panel hesabına bağlı eğitmen (eğitmen girişi).</summary>
        Instructor? GetByAppUserId(int appUserId);
        /// <summary>Eğitmeni panel giriş hesabına bağlar (null: bağlantıyı kaldırır).</summary>
        OperationResult LinkAppUser(int instructorId, int? appUserId);
        OperationResult Add(Instructor instructor);
        OperationResult Update(Instructor instructor);
    }
}
