// Truy vấn bảng danh mục (loại thu, loại chi, phạm vi) bằng EF Core.
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Model.Dto.Finance.Responses;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt ICategoryRepository trên bảng categories.</summary>
    public sealed class CategoryRepository : ICategoryRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public CategoryRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// Danh mục của một loại kèm số khoản (chưa xóa) đang dùng. Phạm vi được khoản chi tham chiếu qua id lưu dạng chữ
        /// trong cột origin_scope, còn loại thu / chi qua category_id, nên hai trường hợp đếm khác nhau.
        /// </summary>
        public async Task<List<CategoryResponse>> GetListAsync(string kind, CancellationToken cancellationToken)
        {
            var categories = await _dbContext.Categories.AsNoTracking()
                .Where(x => x.Kind == kind)
                .OrderBy(x => x.Id)
                .ToListAsync(cancellationToken);

            var usage = kind == CategoryKinds.Scope
                ? await _dbContext.LedgerEntries.AsNoTracking()
                    .Where(x => x.DeletedAt == null && x.OriginScope != null)
                    .GroupBy(x => x.OriginScope!)
                    .Select(g => new { Key = g.Key, Count = g.LongCount() })
                    .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken)
                : (await _dbContext.LedgerEntries.AsNoTracking()
                    .Where(x => x.DeletedAt == null && x.CategoryId != null)
                    .GroupBy(x => x.CategoryId!.Value)
                    .Select(g => new { Key = g.Key, Count = g.LongCount() })
                    .ToListAsync(cancellationToken))
                    .ToDictionary(x => x.Key.ToString(CultureInfo.InvariantCulture), x => x.Count);

            return categories
                .Select(c => new CategoryResponse
                {
                    Id = c.Id,
                    Name = c.Name,
                    Used = usage.GetValueOrDefault(c.Id.ToString(CultureInfo.InvariantCulture)),
                })
                .ToList();
        }

        /// <summary>Một danh mục theo id và loại (được theo dõi để sửa / xóa); không có thì null.</summary>
        public async Task<Category?> GetByIdAsync(long id, string kind, CancellationToken cancellationToken)
        {
            return await _dbContext.Categories.FirstOrDefaultAsync(x => x.Id == id && x.Kind == kind, cancellationToken);
        }

        /// <summary>Có danh mục id này thuộc loại `kind` không.</summary>
        public async Task<bool> ExistsAsync(long id, string kind, CancellationToken cancellationToken)
        {
            return await _dbContext.Categories.AnyAsync(x => x.Id == id && x.Kind == kind, cancellationToken);
        }

        /// <summary>
        /// Có danh mục cùng loại trùng tên không (bỏ qua `excludeId`). Collation utf8mb4_general_ci nên so không phân biệt
        /// hoa thường, khớp với chỉ mục duy nhất uq_kind_name.
        /// </summary>
        public async Task<bool> NameExistsAsync(string kind, string name, long? excludeId, CancellationToken cancellationToken)
        {
            return await _dbContext.Categories.AnyAsync(
                x => x.Kind == kind && x.Name == name && (excludeId == null || x.Id != excludeId),
                cancellationToken);
        }

        /// <summary>Id của danh mục có đúng tên này trong loại `kind`; không có thì null.</summary>
        public async Task<long?> FindIdByNameAsync(string kind, string name, CancellationToken cancellationToken)
        {
            return await _dbContext.Categories
                .Where(x => x.Kind == kind && x.Name == name)
                .Select(x => (long?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }


        /// <summary>Số khoản đang dùng danh mục (deleted = đếm trong thùng rác). Phạm vi đếm theo cột origin_scope.</summary>
        public async Task<int> CountEntriesAsync(long id, string kind, bool deleted, CancellationToken cancellationToken)
        {
            var query = _dbContext.LedgerEntries.AsNoTracking().Where(x => deleted ? x.DeletedAt != null : x.DeletedAt == null);
            if (kind == CategoryKinds.Scope)
            {
                var scope = id.ToString(CultureInfo.InvariantCulture);
                return await query.CountAsync(x => x.OriginScope == scope, cancellationToken);
            }
            return await query.CountAsync(x => x.CategoryId == id, cancellationToken);
        }

        /// <summary>
        /// Để trống phạm vi của mọi khoản đang dùng phạm vi này (cập nhật thẳng trong database); trả về số khoản đổi.
        /// </summary>
        public async Task<int> ClearScopeAsync(long scopeId, CancellationToken cancellationToken)
        {
            var scope = scopeId.ToString(CultureInfo.InvariantCulture);
            return await _dbContext.LedgerEntries
                .Where(x => x.OriginScope == scope)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.OriginScope, (string?)null), cancellationToken);
        }

        /// <summary>Số khoản chi đã đánh dấu "Đã kiểm tra" (đang khóa) đang dùng phạm vi này, kể cả trong thùng rác.</summary>
        public async Task<int> CountCheckedScopeAsync(long scopeId, CancellationToken cancellationToken)
        {
            var scope = scopeId.ToString(CultureInfo.InvariantCulture);
            return await _dbContext.LedgerEntries.AsNoTracking().CountAsync(x => x.OriginScope == scope && x.CheckedAt != null, cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(Category category) => _dbContext.Categories.Add(category);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(Category category) => _dbContext.Categories.Remove(category);
    }
}
