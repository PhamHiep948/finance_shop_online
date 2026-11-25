// Entity một dòng lịch sử chỉnh sửa.
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Một dòng lịch sử: đối tượng nào (loại + id), thao tác gì, tên hiển thị, ghi chú thêm, các trường đã đổi
    /// (JSON trước / sau) và thời điểm.
    /// </summary>
    public sealed class AuditLog : BaseEntity
    {
        public const int LabelMaxLength = 500;

        public string EntityType { get; set; } = string.Empty;
        public long EntityId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public string? Changes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
