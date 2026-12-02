// Truy vấn bảng trạng thái đơn bằng EF Core.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Model.Dto.Finance.Responses;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt IOrderStatusRepository trên bảng order_statuses.</summary>
    public sealed class OrderStatusRepository : IOrderStatusRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public OrderStatusRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Mọi trạng thái theo thứ tự tạo, kèm số khoản thu chưa xóa đang ở trạng thái đó.</summary>
        public async Task<List<OrderStatusResponse>> GetListAsync(CancellationToken cancellationToken)
        {
            var statuses = await _dbContext.OrderStatuses.AsNoTracking().OrderBy(x => x.Id).ToListAsync(cancellationToken);
            var usage = (await _dbContext.LedgerEntries.AsNoTracking()
                    .Where(x => x.DeletedAt == null && x.Kind == LedgerKinds.Income && x.StatusId != null)
                    .GroupBy(x => x.StatusId!.Value)
                    .Select(g => new { Key = g.Key, Count = g.LongCount() })
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.Key, x => x.Count);

            return statuses
                .Select(x => new OrderStatusResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    Color = x.Color,
                    IsDefault = x.IsDefault,
                    Used = usage.GetValueOrDefault(x.Id),
                })
                .ToList();
        }

        /// <summary>Mọi trạng thái (được theo dõi).</summary>
        public async Task<List<OrderStatus>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.OrderStatuses.OrderBy(x => x.Id).ToListAsync(cancellationToken);
        }

        /// <summary>Một trạng thái theo id (được theo dõi); không có thì null.</summary>
        public async Task<OrderStatus?> GetByIdAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.OrderStatuses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>Có trạng thái id này không.</summary>
        public async Task<bool> ExistsAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.OrderStatuses.AnyAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>
        /// Có trạng thái khác trùng tên không (bỏ qua `excludeId`). Collation không phân biệt hoa thường, khớp chỉ mục duy
        /// nhất uq_status_name.
        /// </summary>
        public async Task<bool> NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken)
        {
            return await _dbContext.OrderStatuses.AnyAsync(x => x.Name == name && (excludeId == null || x.Id != excludeId), cancellationToken);
        }

        /// <summary>Id trạng thái mặc định; không có dòng nào đánh dấu mặc định thì lấy trạng thái tạo đầu tiên.</summary>
        public async Task<long?> GetDefaultIdAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.OrderStatuses.AsNoTracking()
                .OrderByDescending(x => x.IsDefault)
                .ThenBy(x => x.Id)
                .Select(x => (long?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <summary>Đổi cột status_id của mọi khoản đang ở `fromId` sang `toId` (kể cả khoản trong thùng rác).</summary>
        public async Task<int> MoveEntriesAsync(long fromId, long toId, CancellationToken cancellationToken)
        {
            return await _dbContext.LedgerEntries
                .Where(x => x.StatusId == fromId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.StatusId, toId), cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(OrderStatus status) => _dbContext.OrderStatuses.Add(status);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(OrderStatus status) => _dbContext.OrderStatuses.Remove(status);
    }
}
