// Dữ liệu lưu tỷ giá tự nhập (theo tháng hoặc theo ngày).
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Tỷ giá: 1 EUR = EurToUsd USD.</summary>
    public sealed class FxMonthlyRequest
    {
        public decimal EurToUsd { get; set; }
    }
}
