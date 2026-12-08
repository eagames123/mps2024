using Mps2024.Project.Business.Abstract;
using Mps2024.Project.Business.Results;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class InstructorManager : IInstructorService
    {
        private readonly IInstructorDal _dal;

        public InstructorManager(IInstructorDal dal)
        {
            _dal = dal;
        }

        public async Task<List<Instructor>> GetAllAsync(bool onlyActive = false)
        {
            var list = onlyActive ? await _dal.GetAllAsync(x => x.IsActive) : await _dal.GetAllAsync();
            return list.OrderBy(x => x.FullName).ToList();
        }

        public Instructor? GetById(int id) => _dal.Get(x => x.id == id);

        public Instructor? GetByAppUserId(int appUserId) => _dal.Query().FirstOrDefault(x => x.AppUserId == appUserId);

        public OperationResult LinkAppUser(int instructorId, int? appUserId)
        {
            var i = _dal.Get(x => x.id == instructorId);
            if (i == null) return OperationResult.Fail("Eğitmen bulunamadı.");
            if (appUserId.HasValue && _dal.Query().Any(x => x.AppUserId == appUserId && x.id != instructorId))
                return OperationResult.Fail("Bu giriş hesabı başka bir eğitmene bağlı.");
            i.AppUserId = appUserId;
            _dal.Update(i);
            return OperationResult.Ok("Eğitmenin panel hesabı güncellendi.", i.id);
        }

        public OperationResult Add(Instructor instructor)
        {
            if (string.IsNullOrWhiteSpace(instructor.FullName)) return OperationResult.Fail("Ad soyad boş olamaz.");
            instructor.id = 0;
            instructor.FullName = instructor.FullName.Trim();
            instructor.CreatedAt = StudioClock.Now;
            _dal.Add(instructor);
            return OperationResult.Ok("Eğitmen eklendi.", instructor.id);
        }

        public OperationResult Update(Instructor instructor)
        {
            var existing = _dal.Get(x => x.id == instructor.id);
            if (existing == null) return OperationResult.Fail("Eğitmen bulunamadı.");
            if (string.IsNullOrWhiteSpace(instructor.FullName)) return OperationResult.Fail("Ad soyad boş olamaz.");
            existing.FullName = instructor.FullName.Trim();
            existing.Phone = string.IsNullOrWhiteSpace(instructor.Phone) ? null : instructor.Phone.Trim();
            existing.IsActive = instructor.IsActive;
            _dal.Update(existing);
            return OperationResult.Ok("Eğitmen güncellendi.", existing.id);
        }
    }
}
