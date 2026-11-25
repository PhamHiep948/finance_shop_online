// Giao diện truy cập bảng lịch sử chỉnh sửa.
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Requests;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi lịch sử chỉnh sửa.</summary>
    public interface IAuditLogRepository
    {
        /// <summary>Tìm lịch sử theo bộ lọc, trả về một trang và tổng số dòng.</summary>
        Task<(List<AuditLog> Items, long Total)> SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken);

        /// <summary>Thêm một dòng lịch sử (lưu khi commit).</summary>
        void Add(AuditLog log);
    }
}
