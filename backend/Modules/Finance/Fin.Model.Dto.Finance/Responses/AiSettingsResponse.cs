// Cài đặt AI của trợ lý hỏi đáp trả về trang web.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Thứ tự thử các nhà cung cấp AI và cài đặt (key đã che) của từng nhà, theo đúng thứ tự thử.</summary>
    public sealed class AiSettingsResponse
    {
        public List<string> Order { get; set; } = [];
        public List<AiProviderSettingResponse> Providers { get; set; } = [];
    }
}
