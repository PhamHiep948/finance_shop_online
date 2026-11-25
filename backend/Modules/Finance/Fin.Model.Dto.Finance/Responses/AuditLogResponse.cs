// Một dòng lịch sử chỉnh sửa trả về cho trang Lịch sử.
using System.Text.Json;

namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Dòng lịch sử: đối tượng, thao tác, tên hiển thị, ghi chú, các trường đã đổi (JSON trước / sau), thời điểm.
    /// </summary>
    public sealed class AuditLogResponse
    {
        public long Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public long EntityId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public JsonElement? Changes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
