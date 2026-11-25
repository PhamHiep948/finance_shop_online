// Danh sách chữ giao diện mới frontend gom được, gửi lên để admin dịch.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Các chữ tiếng Việt gốc (đã chuẩn hóa) chưa có trong từ điển.</summary>
    public sealed class TranslationDiscoverRequest
    {
        public List<string> Sources { get; set; } = [];
    }
}
