// Giao diện truy cập bảng nhóm báo cáo.
using Fin.Domain.Finance.Entities;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi nhóm báo cáo.</summary>
    public interface ICategoryGroupRepository
    {
        /// <summary>Mọi nhóm báo cáo.</summary>
        Task<List<CategoryGroup>> GetListAsync(CancellationToken cancellationToken);

        /// <summary>Một nhóm theo id; không có thì null.</summary>
        Task<CategoryGroup?> GetByIdAsync(long id, CancellationToken cancellationToken);

        /// <summary>Đã có nhóm trùng tên chưa (bỏ qua nhóm `excludeId` khi đổi tên).</summary>
        Task<bool> NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken);

        /// <summary>Thêm nhóm (lưu khi commit).</summary>
        void Add(CategoryGroup group);

        /// <summary>Xóa nhóm (lưu khi commit).</summary>
        void Remove(CategoryGroup group);
    }
}
