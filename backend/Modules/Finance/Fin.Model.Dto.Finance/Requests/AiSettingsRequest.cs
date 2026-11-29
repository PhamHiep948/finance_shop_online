// Cài đặt AI của trợ lý hỏi đáp gửi lên từ trang web: thứ tự thử và cài đặt từng nhà cung cấp.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Thứ tự thử các nhà cung cấp AI (bỏ trống = giữ thứ tự cũ) và cài đặt của những nhà cần đổi.</summary>
    public sealed class AiSettingsRequest
    {
        public List<string> Order { get; set; } = [];
        public List<AiProviderSettingRequest> Providers { get; set; } = [];
    }
}
