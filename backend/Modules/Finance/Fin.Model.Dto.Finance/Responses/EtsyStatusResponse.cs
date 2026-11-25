// Trạng thái kết nối Etsy.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Đã điền key chưa (lỗi key nếu có), đã kết nối tài khoản chưa, shop id, địa chỉ quay về sau khi đăng nhập Etsy,
    /// và đã sẵn sàng lấy dữ liệu chưa.
    /// </summary>
    public sealed class EtsyStatusResponse
    {
        public bool Configured { get; set; }
        public string? KeyError { get; set; }
        public bool Connected { get; set; }
        public string ShopId { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = string.Empty;
        public bool Ready { get; set; }
    }
}
