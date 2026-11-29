// Cài đặt một nhà cung cấp AI gửi lên từ trang web (key mới, model, địa chỉ API).
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>
    /// Cài đặt một nhà cung cấp AI. `ApiKey` bỏ trống = giữ key cũ (trang web không bao giờ nhận lại key đã lưu nên không gửi
    /// lại được); `ClearKey` = xóa key; `Model` / `BaseUrl` để null = giữ giá trị cũ.
    /// </summary>
    public sealed class AiProviderSettingRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? ApiKey { get; set; }
        public bool ClearKey { get; set; }
        public string? Model { get; set; }
        public string? BaseUrl { get; set; }
    }
}
