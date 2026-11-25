// Dữ liệu bật / tắt đồng bộ Etsy tự động.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Bật / tắt đồng bộ tự động và chu kỳ chạy (phút).</summary>
    public sealed class EtsyAutoSyncRequest
    {
        public bool Enabled { get; set; }
        public int IntervalMinutes { get; set; } = 60;
    }
}
