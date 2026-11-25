// Truy vấn bảng từ điển dịch giao diện bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt ITranslationRepository trên bảng translations.</summary>
    public sealed class TranslationRepository : ITranslationRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public TranslationRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Mọi dòng, sắp theo chữ gốc.</summary>
        public async Task<List<Translation>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.Translations.AsNoTracking().OrderBy(x => x.Source).ToListAsync(cancellationToken);
        }

        /// <summary>Các dòng có mã SHA-256 trong danh sách (được theo dõi để sửa).</summary>
        public async Task<List<Translation>> GetByHashesAsync(IReadOnlyCollection<string> hashes, CancellationToken cancellationToken)
        {
            return await _dbContext.Translations.Where(x => hashes.Contains(x.SourceHash)).ToListAsync(cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(Translation translation) => _dbContext.Translations.Add(translation);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(Translation translation) => _dbContext.Translations.Remove(translation);
    }
}
