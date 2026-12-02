// Dữ liệu thêm / sửa shop.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>
    /// Tên, màu nhãn (#RRGGBB), key app Etsy (ApiKey = Keystring, SharedSecret) và mã shop Etsy (để trống = tự lấy khi kết
    /// nối). Khi sửa: trường null thì giữ nguyên; ApiKey / SharedSecret để trống cũng giữ nguyên (không phải gõ lại key).
    /// </summary>
    public sealed class ShopRequest
    {
        public string? Name { get; set; }
        public string? Color { get; set; }
        public string? ApiKey { get; set; }
        public string? SharedSecret { get; set; }
        public string? EtsyShopId { get; set; }
    }
}
