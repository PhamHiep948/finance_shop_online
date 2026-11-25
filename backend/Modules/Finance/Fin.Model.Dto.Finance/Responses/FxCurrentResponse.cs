// Tỷ giá đang dùng hôm nay.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Tỷ giá EUR ↔ USD, ngày của tỷ giá, lấy tự động từ ECB (Auto) hay người dùng tự nhập (Manual).</summary>
    public sealed class FxCurrentResponse
    {
        public decimal EurToUsd { get; set; }
        public decimal UsdToEur { get; set; }
        public string Date { get; set; } = string.Empty;
        public bool Auto { get; set; }
        public bool Manual { get; set; }
    }
}
