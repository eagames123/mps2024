using Mps2024.Project.Business.Abstract;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class StudioSettingManager : IStudioSettingService
    {
        private readonly IStudioSettingDal _dal;

        public StudioSettingManager(IStudioSettingDal dal)
        {
            _dal = dal;
        }

        public async Task<List<StudioSetting>> GetAllAsync()
        {
            return (await _dal.GetAll()).OrderBy(x => x.id).ToList();
        }

        public string Get(string key, string defaultValue)
        {
            return _dal.GetAllQeuryable().Where(x => x.Key == key).Select(x => x.Value).FirstOrDefault() ?? defaultValue;
        }

        public int GetInt(string key, int defaultValue)
        {
            return int.TryParse(Get(key, string.Empty), out var v) ? v : defaultValue;
        }

        public bool GetBool(string key, bool defaultValue)
        {
            return bool.TryParse(Get(key, string.Empty), out var v) ? v : defaultValue;
        }

        public void Set(string key, string value)
        {
            var existing = _dal.GetById(x => x.Key == key);
            if (existing == null)
            {
                _dal.Add(new StudioSetting { Key = key, Value = value });
            }
            else
            {
                existing.Value = value;
                _dal.Update(existing);
            }
        }
    }
}
