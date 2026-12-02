// Dữ liệu thêm / sửa trạng thái đơn.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Tên, màu (#RRGGBB) và có đặt làm trạng thái mặc định không; khi sửa, trường để trống thì giữ nguyên.</summary>
    public sealed class OrderStatusRequest
    {
        public string? Name { get; set; }
        public string? Color { get; set; }
        public bool? IsDefault { get; set; }
    }
}
