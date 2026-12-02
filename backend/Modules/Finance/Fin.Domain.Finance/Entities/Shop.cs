// Entity shop Etsy: mỗi shop có tên, màu nhãn; key và token Etsy của shop lưu trong file trên máy (không ở database).
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Một shop bán hàng (thường là một shop Etsy). Khoản thu / chi có thể gắn với một shop để xem và cộng báo cáo theo
    /// từng shop. Key Etsy (ApiKey, SharedSecret) và token đăng nhập không nằm ở đây mà trong file etsy.shops.json, để
    /// database và file sao lưu database không chứa thông tin bí mật.
    /// </summary>
    public sealed class Shop : BaseEntity
    {
        /// <summary>Màu dùng khi người dùng không chọn màu.</summary>
        public const string DefaultColor = "#F1641E";

        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = DefaultColor;
    }
}
