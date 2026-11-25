// Trạng thái key và kết nối Etsy.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>Đã điền key chưa, key có lỗi gì, đã kết nối tài khoản chưa, shop id, địa chỉ quay về.</summary>
    public sealed record EtsyConnectionStatus(bool Configured, string? KeyError, bool Connected, string ShopId, string RedirectUri)
    {
        /// <summary>Sẵn sàng gọi API: có key hợp lệ và đã kết nối.</summary>
        public bool Ready => Configured && KeyError is null && Connected;
    }
}
