// Truy vấn bảng lượt xem / yêu thích sản phẩm Etsy theo ngày bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt IEtsyListingStatRepository trên bảng etsy_listing_daily.</summary>
    public sealed class EtsyListingStatRepository : IEtsyListingStatRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public EtsyListingStatRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Ngày nhỏ nhất có ghi số của shop; shop chưa có dòng nào thì null.</summary>
        public async Task<DateOnly?> GetFirstDateAsync(long shopId, CancellationToken cancellationToken)
        {
            return await _dbContext.EtsyListingDailyStats.Where(x => x.ShopId == shopId).MinAsync(x => (DateOnly?)x.Date, cancellationToken);
        }

        /// <summary>Với mỗi sản phẩm của shop: tìm ngày gần nhất ≤ `onOrBefore` rồi lấy dòng của ngày đó.</summary>
        public async Task<List<EtsyListingDailyStat>> GetLatestAsync(long shopId, DateOnly onOrBefore, CancellationToken cancellationToken)
        {
            var latest = _dbContext.EtsyListingDailyStats
                .Where(x => x.ShopId == shopId && x.Date <= onOrBefore)
                .GroupBy(x => x.ListingId)
                .Select(g => new { ListingId = g.Key, Date = g.Max(x => x.Date) });
            return await _dbContext.EtsyListingDailyStats.AsNoTracking()
                .Join(latest, x => new { x.ListingId, x.Date }, l => new { l.ListingId, l.Date }, (x, _) => x)
                .ToListAsync(cancellationToken);
        }

        /// <summary>Các dòng của đúng một ngày (được theo dõi để cập nhật số trong ngày).</summary>
        public async Task<List<EtsyListingDailyStat>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken)
        {
            return await _dbContext.EtsyListingDailyStats.Where(x => x.Date == date).ToListAsync(cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(EtsyListingDailyStat stat) => _dbContext.EtsyListingDailyStats.Add(stat);
    }
}
