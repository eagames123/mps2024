using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IInstructorService
    {
        Task<List<Instructor>> GetAllAsync(bool onlyActive = false);
        Instructor? GetById(int id);
        OperationResult Add(Instructor instructor);
        OperationResult Update(Instructor instructor);
    }
}
