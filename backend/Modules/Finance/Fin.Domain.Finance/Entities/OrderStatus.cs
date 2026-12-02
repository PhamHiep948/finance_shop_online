// Entity trạng thái đơn: người dùng tự tạo, tự đặt màu, chọn một trạng thái mặc định cho đơn mới.
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Trạng thái đơn (khoản thu): tên hiển thị, màu của nhãn (dạng #RRGGBB) và có phải trạng thái mặc định không. Đơn
    /// mới (thêm tay hoặc nhập từ Etsy) không chọn trạng thái thì nhận trạng thái mặc định; luôn chỉ có một trạng thái
    /// mặc định.
    /// </summary>
    public sealed class OrderStatus : BaseEntity
    {
        /// <summary>Màu dùng khi người dùng không chọn màu.</summary>
        public const string DefaultColor = "#64748B";

        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = DefaultColor;
        public bool IsDefault { get; set; }
    }
}
