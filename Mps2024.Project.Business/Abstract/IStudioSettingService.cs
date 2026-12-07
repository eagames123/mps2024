using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IStudioSettingService
    {
        Task<List<StudioSetting>> GetAllAsync();
        string Get(string key, string defaultValue);
        int GetInt(string key, int defaultValue);
        bool GetBool(string key, bool defaultValue);
        void Set(string key, string value);
    }
}
