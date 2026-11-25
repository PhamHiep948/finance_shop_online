// Cấu hình chung của API (mục AppSettings trong appsettings.json).
namespace Fin.Presentation.Shared.Options
{
    /// <summary>Cấu hình chung của API.</summary>
    public sealed class AppSettingOption
    {
        /// <summary>Bật thì lỗi 500 trả kèm chi tiết lỗi (chỉ nên bật khi phát triển).</summary>
        public bool EnableErrorDetail { get; set; }
    }
}
