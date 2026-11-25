// Truy vấn bảng tỷ giá theo tháng bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt IFxMonthlyRateRepository trên bảng fx_monthly.</summary>
    public sealed class FxMonthlyRateRepository : IFxMonthlyRateRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public FxMonthlyRateRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Mọi tỷ giá theo tháng (tháng mới trước), dạng yyyy-MM → tỷ giá.</summary>
        public async Task<Dictionary<string, decimal>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.FxMonthlyRates.AsNoTracking()
                .OrderByDescending(x => x.Month)
                .ToDictionaryAsync(x => x.Month, x => x.EurToUsd, cancellationToken);
        }

        /// <summary>Tỷ giá của một tháng (được theo dõi để sửa / xóa); không có thì null.</summary>
        public async Task<FxMonthlyRate?> GetAsync(string month, CancellationToken cancellationToken)
        {
            return await _dbContext.FxMonthlyRates.FirstOrDefaultAsync(x => x.Month == month, cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(FxMonthlyRate rate) => _dbContext.FxMonthlyRates.Add(rate);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(FxMonthlyRate rate) => _dbContext.FxMonthlyRates.Remove(rate);
    }
}
