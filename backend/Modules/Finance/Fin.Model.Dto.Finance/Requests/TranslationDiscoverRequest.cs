// Danh sách chữ giao diện mới frontend gom được, gửi lên để admin dịch.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>
    /// Các chữ tiếng Việt gốc (đã chuẩn hóa) web gặp trên màn hình và trang đang hiện chúng (`Page`, ví dụ "/reports";
    /// bỏ trống = chữ của khung chung như menu, hoặc API xóa chữ không cần trang).
    /// </summary>
    public sealed class TranslationDiscoverRequest
    {
        public List<string> Sources { get; set; } = [];
        public string? Page { get; set; }
    }
}
