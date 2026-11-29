// Cài đặt một nhà cung cấp AI trả về trang web (key đã che).
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Cài đặt một nhà cung cấp AI: tên, đã có key chưa, key đã che (chỉ còn 4 ký tự cuối để nhận ra key nào, không bao giờ
    /// trả nguyên key), model và địa chỉ API.
    /// </summary>
    public sealed class AiProviderSettingResponse
    {
        public string Name { get; set; } = string.Empty;
        public bool HasKey { get; set; }
        public string KeyHint { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = string.Empty;
    }
}
