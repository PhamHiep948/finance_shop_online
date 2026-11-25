// Một tháng trong bảng tỷ giá theo tháng.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Tháng (yyyy-MM), tỷ giá tự nhập (nếu có) và tỷ giá ECB của tháng.</summary>
    public sealed class FxMonthRowResponse
    {
        public string Month { get; set; } = string.Empty;
        public decimal? Manual { get; set; }
        public decimal? Ecb { get; set; }
    }
}
