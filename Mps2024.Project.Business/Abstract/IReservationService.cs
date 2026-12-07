using Mps2024.Project.Business.Results;
using Mps2024.Project.Entities.Entities.Concrete;
using Mps2024.Project.Entities.Entities.Enums;

namespace Mps2024.Project.Business.Abstract
{
    public interface IReservationService
    {
        /// <summary>
        /// Derse kayıt. customerPackageId boşsa uygun paket otomatik seçilir.
        /// byCustomer: müşteri panelden mi yapıyor (geçmiş derse kayıt ve paketsiz kayıt yapamaz).
        /// withoutPackage: yalnızca yönetici; paketten düşmeyen kayıt (örn. tanışma dersi).
        /// </summary>
        OperationResult Book(int sessionId, int customerId, int? customerPackageId = null, bool byCustomer = false, bool withoutPackage = false);

        /// <summary>Kaydı iptal eder. deductLesson: ders yine de paketten düşsün mü (yönetici karar verir).</summary>
        OperationResult Cancel(int reservationId, bool deductLesson, bool byCustomer = false);

        /// <summary>Yoklama: Geldi / Gelmedi (ikisi de paketten düşer) ya da tekrar Rezerve.</summary>
        OperationResult SetStatus(int reservationId, ReservationStatus status);

        /// <summary>Yönetici sonradan "paketten düşsün / düşmesin" kararını değiştirebilir.</summary>
        OperationResult SetDeducts(int reservationId, bool deductsLesson);

        /// <summary>Müşterinin ders geçmişi ve gelecek dersleri.</summary>
        Task<List<Reservation>> GetCustomerReservationsAsync(int customerId);
    }
}
