// Dữ liệu một shop trả cho frontend (không kèm key bí mật).
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Shop: tên, màu, số khoản thu / chi đang dùng; đã điền key chưa (kèm 4 ký tự cuối của ApiKey để nhận ra), đã kết
    /// nối Etsy chưa, mã shop Etsy (người dùng điền hoặc tự lấy khi kết nối), mã shop Etsy người dùng tự điền.
    /// </summary>
    public sealed class ShopResponse
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public long Used { get; set; }
        public bool Configured { get; set; }
        public string? ApiKeyHint { get; set; }
        public bool Connected { get; set; }
        public string? EtsyShopId { get; set; }
        public string? ManualEtsyShopId { get; set; }
    }
}
