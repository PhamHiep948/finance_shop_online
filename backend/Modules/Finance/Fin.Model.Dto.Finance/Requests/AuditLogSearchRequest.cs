// Điều kiện tìm lịch sử chỉnh sửa gửi lên từ trang Lịch sử.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>
    /// Bộ lọc lịch sử: trang, cỡ trang, loại đối tượng, thao tác, id đối tượng, chữ tìm kiếm, khoảng ngày (yyyy-MM-dd).
    /// </summary>
    public sealed class AuditLogSearchRequest
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 30;
        public string? EntityType { get; set; }
        public string? Action { get; set; }
        public long? EntityId { get; set; }
        public string? Search { get; set; }
        public string? DateFrom { get; set; }
        public string? DateTo { get; set; }
    }
}
