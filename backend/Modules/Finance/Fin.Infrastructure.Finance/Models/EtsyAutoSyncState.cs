// Trạng thái đồng bộ Etsy tự động, lưu trong file JSON.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>
    /// Trạng thái đồng bộ tự động: bật / tắt, chu kỳ (phút), số ngày nhìn lại, lần chạy gần nhất, số đơn đã nhập, lỗi.
    /// </summary>
    public sealed class EtsyAutoSyncState
    {
        public bool Enabled { get; set; }
        public int IntervalMinutes { get; set; } = 60;
        public int LookbackDays { get; set; } = 14;
        public DateTime? LastRunAt { get; set; }
        public int LastImported { get; set; }
        public int TotalImported { get; set; }
        /// <summary>
        /// Phần phí quảng cáo (luôn cập nhật theo Etsy): lần chạy gần nhất; LastAdsImported = số tháng đã ghi / cập nhật;
        /// AdsError = lỗi của lần đó.
        /// </summary>
        public DateTime? AdsLastRunAt { get; set; }
        public int LastAdsImported { get; set; }
        public string? AdsError { get; set; }
        public string? LastError { get; set; }
    }
}
