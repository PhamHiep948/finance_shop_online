// Truy vấn bảng tỷ giá theo ngày bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt IFxDailyRateRepository trên bảng fx_daily.</summary>
    public sealed class FxDailyRateRepository : IFxDailyRateRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public FxDailyRateRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Mọi tỷ giá theo ngày, dạng ngày → tỷ giá.</summary>
        public async Task<Dictionary<DateOnly, decimal>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.FxDailyRates.AsNoTracking()
                .ToDictionaryAsync(x => x.Date, x => x.EurToUsd, cancellationToken);
        }

        /// <summary>Tỷ giá của một ngày (được theo dõi để sửa / xóa); không có thì null.</summary>
        public async Task<FxDailyRate?> GetAsync(DateOnly date, CancellationToken cancellationToken)
        {
            return await _dbContext.FxDailyRates.FirstOrDefaultAsync(x => x.Date == date, cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(FxDailyRate rate) => _dbContext.FxDailyRates.Add(rate);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(FxDailyRate rate) => _dbContext.FxDailyRates.Remove(rate);
    }
}
