using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IClassSessionService
    {
        /// <summary>[from, to) aralığındaki dersler, dolu/boş yer bilgisiyle.</summary>
        Task<List<ClassSessionSummary>> GetSessionsAsync(DateTime from, DateTime to);
        ClassSession? GetById(int id);

        /// <summary>Yeni ders. Kapasite/süre 0 gelirse ayarlardaki varsayılan (3 kişi) kullanılır.</summary>
        OperationResult Add(ClassSession session);
        /// <summary>Aynı dersi art arda gelen haftalara da ekler (weeks = toplam hafta sayısı, en az 1).</summary>
        OperationResult AddWeekly(ClassSession session, int weeks);
        OperationResult Update(ClassSession session);
        /// <summary>Dersi iptal eder; tüm rezervasyonlar iptal olur ve paketten düşmez.</summary>
        OperationResult Cancel(int sessionId);
    }
}
