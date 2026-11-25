// Entity tỷ giá EUR → USD người dùng tự nhập cho một ngày.
namespace Fin.Domain.Finance.Entities
{
    /// <summary>Tỷ giá tự nhập cho một ngày; chỉ ngày đó dùng tỷ giá này thay cho tỷ giá của tháng.</summary>
    public sealed class FxDailyRate
    {
        public DateOnly Date { get; set; }
        public decimal EurToUsd { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
