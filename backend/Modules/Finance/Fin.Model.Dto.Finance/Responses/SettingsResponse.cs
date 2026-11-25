// Cấu hình chung gửi cho frontend khi tải trang.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Cấu hình chung: hiện chỉ có khóa sổ.</summary>
    public sealed class SettingsResponse
    {
        public PeriodLockResponse PeriodLock { get; set; } = new();
    }
}
