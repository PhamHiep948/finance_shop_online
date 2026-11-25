// Cấu hình khóa sổ gửi cho frontend.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Có bật khóa sổ không, khóa theo quý hay tháng, số ngày gia hạn sau kỳ, và ngày hôm nay theo máy chủ.
    /// </summary>
    public sealed class PeriodLockResponse
    {
        public bool Enabled { get; set; }
        public string Period { get; set; } = string.Empty;
        public int GraceDays { get; set; }
        public string Today { get; set; } = string.Empty;
    }
}
