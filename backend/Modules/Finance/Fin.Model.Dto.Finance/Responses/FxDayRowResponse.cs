// Một ngày trong lịch tỷ giá.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Một ngày của lịch tỷ giá.</summary>
    public sealed class FxDayRowResponse
    {
        public string Date { get; set; } = string.Empty;
        /// <summary>Tỷ giá tự nhập riêng cho ngày này.</summary>
        public decimal? Manual { get; set; }
        /// <summary>Tỷ giá tự nhập cho cả tháng.</summary>
        public decimal? Monthly { get; set; }
        /// <summary>Tỷ giá tham chiếu ECB công bố ngày đó (không có vào cuối tuần, ngày lễ).</summary>
        public decimal? Ecb { get; set; }
        /// <summary>
        /// Tỷ giá app dùng để quy đổi ngày này; Source cho biết lấy từ đâu: DAILY, MONTHLY hoặc DEFAULT (1 EUR = 1 USD).
        /// </summary>
        public decimal Used { get; set; }
        public string Source { get; set; } = string.Empty;
    }
}
