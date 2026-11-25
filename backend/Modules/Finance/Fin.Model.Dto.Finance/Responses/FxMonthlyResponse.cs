// Tỷ giá tự nhập của một tháng.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Tháng (yyyy-MM) và tỷ giá 1 EUR = EurToUsd USD.</summary>
    public sealed class FxMonthlyResponse
    {
        public string Month { get; set; } = string.Empty;
        public decimal EurToUsd { get; set; }
    }
}
