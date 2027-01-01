// Giao diện truy cập bảng danh mục (loại thu, loại chi, phạm vi).
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi danh mục.</summary>
    public interface ICategoryRepository
    {
        /// <summary>Danh mục của một loại, kèm số khoản đang dùng.</summary>
        Task<List<CategoryResponse>> GetListAsync(string kind, CancellationToken cancellationToken);

        /// <summary>Một danh mục theo id và loại; không có thì null.</summary>
        Task<Category?> GetByIdAsync(long id, string kind, CancellationToken cancellationToken);

        /// <summary>Có danh mục id này thuộc loại `kind` không.</summary>
        Task<bool> ExistsAsync(long id, string kind, CancellationToken cancellationToken);

        /// <summary>Đã có danh mục cùng loại trùng tên chưa (bỏ qua `excludeId` khi đổi tên).</summary>
        Task<bool> NameExistsAsync(string kind, string name, long? excludeId, CancellationToken cancellationToken);

        /// <summary>Id của danh mục có tên này trong loại `kind`; không có thì null.</summary>
        Task<long?> FindIdByNameAsync(string kind, string name, CancellationToken cancellationToken);


        /// <summary>Số khoản đang dùng danh mục (deleted = đếm khoản trong thùng rác thay vì khoản đang dùng).</summary>
        Task<int> CountEntriesAsync(long id, string kind, bool deleted, CancellationToken cancellationToken);

        /// <summary>
        /// Để trống phạm vi của mọi khoản chi đang dùng phạm vi này (trước khi xóa phạm vi); trả về số khoản đổi.
        /// </summary>
        Task<int> ClearScopeAsync(long scopeId, CancellationToken cancellationToken);

        /// <summary>Số khoản chi đã đánh dấu "Đã kiểm tra" (đang khóa) đang dùng phạm vi này.</summary>
        Task<int> CountCheckedScopeAsync(long scopeId, CancellationToken cancellationToken);

        /// <summary>Thêm danh mục (lưu khi commit).</summary>
        void Add(Category category);

        /// <summary>Xóa danh mục (lưu khi commit).</summary>
        void Remove(Category category);
    }
}
