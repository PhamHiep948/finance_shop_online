// Entity tỷ giá EUR → USD người dùng tự nhập cho một tháng.
namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Tỷ giá tự nhập của một tháng (yyyy-MM): 1 EUR = EurToUsd USD, chỉ nhận trong khoảng MinEurToUsd – MaxEurToUsd.
    /// </summary>
    public sealed class FxMonthlyRate
    {
        public const decimal MinEurToUsd = 0.5m;
        public const decimal MaxEurToUsd = 3m;

        public string Month { get; set; } = string.Empty;
        public decimal EurToUsd { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
