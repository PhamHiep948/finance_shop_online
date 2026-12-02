// Dữ liệu đổi trạng thái của một khoản thu (đơn).
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Id trạng thái mới của đơn.</summary>
    public sealed class IncomeStatusRequest
    {
        public long StatusId { get; set; }
    }
}
