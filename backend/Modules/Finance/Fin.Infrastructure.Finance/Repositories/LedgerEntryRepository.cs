// Truy vấn bảng khoản thu / khoản chi bằng EF Core.
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Mappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt ILedgerEntryRepository trên bảng ledger_entries.</summary>
    public sealed class LedgerEntryRepository : ILedgerEntryRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public LedgerEntryRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// Danh sách khoản chưa xóa của một loại: lọc theo chữ trong mô tả và khoảng ngày, sắp mới nhất trước, lấy một
        /// trang kèm số chứng từ của mỗi khoản; trả về trang đó và tổng số dòng.
        /// </summary>
        public async Task<(List<LedgerEntryResponse> Items, long Total)> SearchAsync(string kind, LedgerSearchRequest request, CancellationToken cancellationToken)
        {
            var query = _dbContext.LedgerEntries.AsNoTracking().Where(x => x.Kind == kind && x.DeletedAt == null);
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(x => x.Description.Contains(search));
            }
            if (TryParseDate(request.DateFrom, out var from))
            {
                query = query.Where(x => x.Date >= from);
            }
            if (TryParseDate(request.DateTo, out var to))
            {
                query = query.Where(x => x.Date <= to);
            }

            var total = await query.LongCountAsync(cancellationToken);
            var rows = await query
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(x => new { Entry = x, AttachmentCount = x.Attachments.Count })
                .ToListAsync(cancellationToken);

            return (rows.Select(r => LedgerEntryMapper.ToResponse(r.Entry, r.AttachmentCount)).ToList(), total);
        }

        /// <summary>Một khoản chưa xóa (đúng loại) kèm số chứng từ, dạng trả về; không có thì null.</summary>
        public async Task<LedgerEntryResponse?> GetResponseAsync(string kind, long id, CancellationToken cancellationToken)
        {
            var row = await _dbContext.LedgerEntries.AsNoTracking()
                .Where(x => x.Kind == kind && x.Id == id && x.DeletedAt == null)
                .Select(x => new { Entry = x, AttachmentCount = x.Attachments.Count })
                .FirstOrDefaultAsync(cancellationToken);
            return row is null ? null : LedgerEntryMapper.ToResponse(row.Entry, row.AttachmentCount);
        }

        /// <summary>Một khoản bất kể loại / đã xóa, kèm số chứng từ, dạng trả về; không có thì null.</summary>
        public async Task<LedgerEntryResponse?> GetAnyResponseAsync(long id, CancellationToken cancellationToken)
        {
            var row = await _dbContext.LedgerEntries.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new { Entry = x, AttachmentCount = x.Attachments.Count })
                .FirstOrDefaultAsync(cancellationToken);
            return row is null ? null : LedgerEntryMapper.ToResponse(row.Entry, row.AttachmentCount);
        }

        /// <summary>Các khoản trong thùng rác, khoản xóa gần nhất trước, kèm số chứng từ.</summary>
        public async Task<List<LedgerEntryResponse>> GetDeletedResponsesAsync(CancellationToken cancellationToken)
        {
            var rows = await _dbContext.LedgerEntries.AsNoTracking()
                .Where(x => x.DeletedAt != null)
                .OrderByDescending(x => x.DeletedAt)
                .ThenByDescending(x => x.Id)
                .Select(x => new { Entry = x, AttachmentCount = x.Attachments.Count })
                .ToListAsync(cancellationToken);
            return rows.Select(r => LedgerEntryMapper.ToResponse(r.Entry, r.AttachmentCount)).ToList();
        }

        /// <summary>Entity một khoản chưa xóa (đúng loại), được theo dõi để sửa; không có thì null.</summary>
        public async Task<LedgerEntry?> GetAsync(string kind, long id, CancellationToken cancellationToken)
        {
            return await _dbContext.LedgerEntries.FirstOrDefaultAsync(x => x.Kind == kind && x.Id == id && x.DeletedAt == null, cancellationToken);
        }

        /// <summary>Entity một khoản bất kể loại / đã xóa, được theo dõi để sửa; không có thì null.</summary>
        public async Task<LedgerEntry?> GetAnyAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.LedgerEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>Các khoản trong thùng rác, chỉ lấy khoản xóa trước `deletedBefore` nếu có.</summary>
        public async Task<List<LedgerEntry>> GetDeletedAsync(DateTime? deletedBefore, CancellationToken cancellationToken)
        {
            var query = _dbContext.LedgerEntries.Where(x => x.DeletedAt != null);
            if (deletedBefore is not null)
            {
                query = query.Where(x => x.DeletedAt < deletedBefore);
            }
            return await query.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Các khoản chi gắn với khoản thu (tiền xưởng / ship), theo thứ tự tạo; deleted = lấy khoản trong thùng rác.
        /// </summary>
        public async Task<List<LedgerEntry>> GetLinkedExpensesAsync(long incomeId, bool deleted, CancellationToken cancellationToken)
        {
            return await _dbContext.LedgerEntries
                .Where(x => x.Kind == LedgerKinds.Expense && x.LinkedIncomeId == incomeId && (deleted ? x.DeletedAt != null : x.DeletedAt == null))
                .OrderBy(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Những mã đơn trong danh sách đã có khoản. Khoản trong thùng rác cũng tính là đã có, để đơn Etsy đã xóa không bị
        /// nhập lại âm thầm.
        /// </summary>
        public async Task<HashSet<string>> GetExistingOrderCodesAsync(string salesChannel, IReadOnlyCollection<string> orderCodes, CancellationToken cancellationToken, string kind = LedgerKinds.Income)
        {
            if (orderCodes.Count == 0)
            {
                return [];
            }

            var codes = await _dbContext.LedgerEntries.AsNoTracking()
                .Where(x => x.Kind == kind && x.SalesChannel == salesChannel && x.OrderCode != null && orderCodes.Contains(x.OrderCode))
                .Select(x => x.OrderCode!)
                .ToListAsync(cancellationToken);
            return codes.ToHashSet();
        }

        /// <summary>Các khoản (kể cả đã xóa, được theo dõi để sửa) của loại và kênh bán này có mã đơn trong danh sách.</summary>
        public async Task<List<LedgerEntry>> GetByOrderCodesAsync(string kind, string salesChannel, IReadOnlyCollection<string> orderCodes, CancellationToken cancellationToken)
        {
            if (orderCodes.Count == 0)
            {
                return [];
            }
            return await _dbContext.LedgerEntries
                .Where(x => x.Kind == kind && x.SalesChannel == salesChannel && x.OrderCode != null && orderCodes.Contains(x.OrderCode))
                .ToListAsync(cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(LedgerEntry entry) => _dbContext.LedgerEntries.Add(entry);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(LedgerEntry entry) => _dbContext.LedgerEntries.Remove(entry);

        /// <summary>Đọc ngày dạng yyyy-MM-dd; sai dạng thì false.</summary>
        private static bool TryParseDate(string? value, out DateOnly date) =>
            DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
