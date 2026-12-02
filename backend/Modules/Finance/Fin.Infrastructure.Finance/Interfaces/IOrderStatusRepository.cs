// Giao diện truy cập bảng trạng thái đơn.
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi trạng thái đơn.</summary>
    public interface IOrderStatusRepository
    {
        /// <summary>Mọi trạng thái kèm số khoản thu (chưa xóa) đang dùng.</summary>
        Task<List<OrderStatusResponse>> GetListAsync(CancellationToken cancellationToken);

        /// <summary>Mọi trạng thái (được theo dõi để sửa cờ mặc định).</summary>
        Task<List<OrderStatus>> GetAllAsync(CancellationToken cancellationToken);

        /// <summary>Một trạng thái theo id (được theo dõi để sửa / xóa); không có thì null.</summary>
        Task<OrderStatus?> GetByIdAsync(long id, CancellationToken cancellationToken);

        /// <summary>Có trạng thái id này không.</summary>
        Task<bool> ExistsAsync(long id, CancellationToken cancellationToken);

        /// <summary>Đã có trạng thái trùng tên chưa (bỏ qua `excludeId` khi sửa).</summary>
        Task<bool> NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken);

        /// <summary>Id của trạng thái mặc định; chưa có trạng thái nào thì null.</summary>
        Task<long?> GetDefaultIdAsync(CancellationToken cancellationToken);

        /// <summary>Chuyển mọi khoản (kể cả trong thùng rác) từ trạng thái `fromId` sang `toId`; trả về số khoản đã chuyển.</summary>
        Task<int> MoveEntriesAsync(long fromId, long toId, CancellationToken cancellationToken);

        /// <summary>Thêm trạng thái (lưu khi commit).</summary>
        void Add(OrderStatus status);

        /// <summary>Xóa trạng thái (lưu khi commit).</summary>
        void Remove(OrderStatus status);
    }
}
