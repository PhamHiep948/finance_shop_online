// Truy vấn bảng nhóm báo cáo bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt ICategoryGroupRepository trên bảng category_groups.</summary>
    public sealed class CategoryGroupRepository : ICategoryGroupRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public CategoryGroupRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Mọi nhóm, theo thứ tự tạo.</summary>
        public async Task<List<CategoryGroup>> GetListAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.CategoryGroups.AsNoTracking().OrderBy(x => x.Id).ToListAsync(cancellationToken);
        }

        /// <summary>Một nhóm theo id (được theo dõi để sửa / xóa); không có thì null.</summary>
        public async Task<CategoryGroup?> GetByIdAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.CategoryGroups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>Có nhóm khác trùng tên không (bỏ qua nhóm `excludeId`).</summary>
        public async Task<bool> NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken)
        {
            return await _dbContext.CategoryGroups.AnyAsync(x => x.Name == name && (excludeId == null || x.Id != excludeId), cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(CategoryGroup group) => _dbContext.CategoryGroups.Add(group);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(CategoryGroup group) => _dbContext.CategoryGroups.Remove(group);
    }
}
