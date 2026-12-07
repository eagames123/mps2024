namespace Mps2024.Project.Business.Results
{
    /// <summary>İşlem sonucu: başarılı mı, kullanıcıya gösterilecek Türkçe mesaj ve (varsa) kaydın numarası.</summary>
    public class OperationResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public int? Id { get; init; }

        public static OperationResult Ok(string message = "İşlem tamamlandı.", int? id = null) => new() { Success = true, Message = message, Id = id };
        public static OperationResult Fail(string message) => new() { Success = false, Message = message };
    }
}
