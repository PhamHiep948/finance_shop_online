// Giao diện truy cập bảng khoản thu / khoản chi.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi khoản thu / chi.</summary>
    public interface ILedgerEntryRepository
    {
        /// <summary>Danh sách khoản (chưa xóa) của một loại theo bộ lọc, một trang và tổng số dòng.</summary>
        Task<(List<LedgerEntryResponse> Items, long Total)> SearchAsync(string kind, LedgerSearchRequest request, CancellationToken cancellationToken);

        /// <summary>Một khoản (chưa xóa) dạng trả về cho frontend; không có thì null.</summary>
        Task<LedgerEntryResponse?> GetResponseAsync(string kind, long id, CancellationToken cancellationToken);

        /// <summary>Một khoản bất kể loại và đã xóa hay chưa, dạng trả về cho frontend.</summary>
        Task<LedgerEntryResponse?> GetAnyResponseAsync(long id, CancellationToken cancellationToken);

        /// <summary>Các khoản đang ở thùng rác.</summary>
        Task<List<LedgerEntryResponse>> GetDeletedResponsesAsync(CancellationToken cancellationToken);

        /// <summary>Entity của một khoản (chưa xóa) để sửa; không có thì null.</summary>
        Task<LedgerEntry?> GetAsync(string kind, long id, CancellationToken cancellationToken);

        /// <summary>Entity của một khoản bất kể loại và đã xóa hay chưa.</summary>
        Task<LedgerEntry?> GetAnyAsync(long id, CancellationToken cancellationToken);

        /// <summary>Các khoản trong thùng rác, xóa trước thời điểm `deletedBefore` (null = tất cả).</summary>
        Task<List<LedgerEntry>> GetDeletedAsync(DateTime? deletedBefore, CancellationToken cancellationToken);

        /// <summary>Các khoản chi tiền xưởng / ship gắn với khoản thu (deleted = lấy khoản trong thùng rác).</summary>
        Task<List<LedgerEntry>> GetLinkedExpensesAsync(long incomeId, bool deleted, CancellationToken cancellationToken);

        /// <summary>Những mã đơn trong danh sách đã có khoản (của kênh bán và loại khoản này), để không nhập trùng.</summary>
        Task<HashSet<string>> GetExistingOrderCodesAsync(string salesChannel, IReadOnlyCollection<string> orderCodes, CancellationToken cancellationToken, string kind = LedgerKinds.Income);

        /// <summary>Các khoản (kể cả đã xóa) của loại và kênh bán này có mã đơn nằm trong danh sách.</summary>
        Task<List<LedgerEntry>> GetByOrderCodesAsync(string kind, string salesChannel, IReadOnlyCollection<string> orderCodes, CancellationToken cancellationToken);

        /// <summary>Thêm khoản (lưu khi commit).</summary>
        void Add(LedgerEntry entry);

        /// <summary>Xóa hẳn khoản (lưu khi commit).</summary>
        void Remove(LedgerEntry entry);
    }
}
