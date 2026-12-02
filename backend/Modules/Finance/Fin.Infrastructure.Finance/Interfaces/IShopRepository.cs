// Giao diện truy cập bảng shop.
using Fin.Domain.Finance.Entities;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi shop.</summary>
    public interface IShopRepository
    {
        /// <summary>Mọi shop theo thứ tự tạo (chỉ đọc).</summary>
        Task<List<Shop>> GetAllAsync(CancellationToken cancellationToken);

        /// <summary>Số khoản thu / chi chưa xóa của từng shop (shop không có khoản nào thì không có trong kết quả).</summary>
        Task<Dictionary<long, long>> CountEntriesAsync(CancellationToken cancellationToken);

        /// <summary>Shop có khoản nào không, kể cả khoản trong thùng rác.</summary>
        Task<bool> HasEntriesAsync(long shopId, CancellationToken cancellationToken);

        /// <summary>Một shop theo id (được theo dõi để sửa / xóa); không có thì null.</summary>
        Task<Shop?> GetByIdAsync(long id, CancellationToken cancellationToken);

        /// <summary>Có shop id này không.</summary>
        Task<bool> ExistsAsync(long id, CancellationToken cancellationToken);

        /// <summary>Đã có shop trùng tên chưa (bỏ qua `excludeId` khi sửa).</summary>
        Task<bool> NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken);

        /// <summary>Thêm shop (lưu khi commit).</summary>
        void Add(Shop shop);

        /// <summary>Xóa shop (lưu khi commit).</summary>
        void Remove(Shop shop);
    }
}
