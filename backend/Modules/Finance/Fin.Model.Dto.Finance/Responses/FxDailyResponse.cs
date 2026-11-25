// Tỷ giá tự nhập của một ngày.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Ngày (yyyy-MM-dd) và tỷ giá 1 EUR = EurToUsd USD.</summary>
    public sealed class FxDailyResponse
    {
        public string Date { get; set; } = string.Empty;
        public decimal EurToUsd { get; set; }
    }
}
