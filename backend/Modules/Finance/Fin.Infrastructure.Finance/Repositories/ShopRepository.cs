// Truy vấn bảng shop bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt IShopRepository trên bảng shops.</summary>
    public sealed class ShopRepository : IShopRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public ShopRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Mọi shop theo thứ tự tạo (không theo dõi).</summary>
        public async Task<List<Shop>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.Shops.AsNoTracking().OrderBy(x => x.Id).ToListAsync(cancellationToken);
        }

        /// <summary>Đếm khoản chưa xóa theo shop.</summary>
        public async Task<Dictionary<long, long>> CountEntriesAsync(CancellationToken cancellationToken)
        {
            return (await _dbContext.LedgerEntries.AsNoTracking()
                    .Where(x => x.DeletedAt == null && x.ShopId != null)
                    .GroupBy(x => x.ShopId!.Value)
                    .Select(g => new { Key = g.Key, Count = g.LongCount() })
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.Key, x => x.Count);
        }

        /// <summary>Shop có khoản nào không (kể cả trong thùng rác, vì khóa ngoại vẫn trỏ tới shop).</summary>
        public async Task<bool> HasEntriesAsync(long shopId, CancellationToken cancellationToken)
        {
            return await _dbContext.LedgerEntries.AnyAsync(x => x.ShopId == shopId, cancellationToken);
        }

        /// <summary>Một shop theo id (được theo dõi); không có thì null.</summary>
        public async Task<Shop?> GetByIdAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.Shops.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>Có shop id này không.</summary>
        public async Task<bool> ExistsAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.Shops.AnyAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>
        /// Có shop khác trùng tên không (bỏ qua `excludeId`). Collation không phân biệt hoa thường, khớp chỉ mục duy nhất
        /// uq_shop_name.
        /// </summary>
        public async Task<bool> NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken)
        {
            return await _dbContext.Shops.AnyAsync(x => x.Name == name && (excludeId == null || x.Id != excludeId), cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(Shop shop) => _dbContext.Shops.Add(shop);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(Shop shop) => _dbContext.Shops.Remove(shop);
    }
}
