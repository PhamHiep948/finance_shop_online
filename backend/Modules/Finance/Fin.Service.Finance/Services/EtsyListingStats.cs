// Ghi lượt xem / yêu thích sản phẩm Etsy theo ngày và tính số tăng thêm trong một khoảng ngày.
using System.Globalization;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.Services
{
    /// <summary>
    /// Etsy chỉ cho số tích lũy từ khi đăng sản phẩm, nên mỗi lần đọc sản phẩm được lưu thành số của ngày hôm đó;
    /// lượt xem của một khoảng = số ở ngày cuối khoảng − số ở ngày trước khi khoảng bắt đầu.
    /// </summary>
    public sealed class EtsyListingStats
    {
        /// <summary>
        /// Trang sản phẩm đọc danh sách sản phẩm và lượt xem theo khoảng cùng lúc: mỗi lúc chỉ một bên ghi, để hai bên không
        /// cùng thêm một dòng (sản phẩm, ngày).
        /// </summary>
        private static readonly SemaphoreSlim WriteLock = new(1, 1);

        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        /// <summary>Nhận unit of work và đồng hồ.</summary>
        public EtsyListingStats(IFinanceUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        /// <summary>Ngày hôm nay theo giờ máy.</summary>
        private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        /// <summary>
        /// Lưu số lượt xem / yêu thích hiện tại của các sản phẩm thuộc shop `shopId` làm số của hôm nay (đã có dòng hôm nay
        /// thì cập nhật).
        /// </summary>
        public async Task RecordAsync(long shopId, IReadOnlyCollection<EtsyListing> listings, CancellationToken cancellationToken)
        {
            if (listings.Count == 0)
            {
                return;
            }

            await WriteLock.WaitAsync(cancellationToken);
            try
            {
                var today = Today;
                var repository = _unitOfWork.EtsyListingStatRepository;
                var rows = (await repository.GetByDateAsync(today, cancellationToken)).ToDictionary(x => x.ListingId);
                foreach (var listing in listings.DistinctBy(l => l.ListingId))
                {
                    if (rows.TryGetValue(listing.ListingId, out var row))
                    {
                        row.ShopId = shopId;
                        row.Views = listing.Views;
                        row.Favorites = listing.Favorites;
                    }
                    else
                    {
                        repository.Add(new EtsyListingDailyStat
                        {
                            ListingId = listing.ListingId,
                            ShopId = shopId,
                            Date = today,
                            Views = listing.Views,
                            Favorites = listing.Favorites,
                        });
                    }
                }
                await _unitOfWork.CommitAsync(cancellationToken);
            }
            finally
            {
                WriteLock.Release();
            }
        }

        /// <summary>
        /// Lượt xem / yêu thích tăng thêm trong from..to của từng sản phẩm thuộc shop `shopId` và tổng cộng. Số gốc là số ngay trước khoảng; nếu
        /// app bắt đầu ghi giữa khoảng thì lấy ngày ghi đầu tiên (Complete = false). Sản phẩm chưa có ở ngày gốc là sản phẩm
        /// đăng sau, nên mọi lượt xem của nó tính vào khoảng. Etsy có thể giảm số (bỏ lượt xem rác) nên hiệu số âm tính là 0.
        /// </summary>
        public async Task<EtsyListingViewsResponse> GetPeriodAsync(long shopId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            var repository = _unitOfWork.EtsyListingStatRepository;
            var first = await repository.GetFirstDateAsync(shopId, cancellationToken);
            var response = new EtsyListingViewsResponse
            {
                From = Iso(from),
                To = Iso(to),
                TrackedSince = first is { } f ? Iso(f) : null,
                Complete = first < from,
            };
            if (first is not { } firstDay || to < firstDay)
            {
                return response;
            }

            var baseDay = from.AddDays(-1) > firstDay ? from.AddDays(-1) : firstDay;
            var before = (await repository.GetLatestAsync(shopId, baseDay, cancellationToken)).ToDictionary(x => x.ListingId);
            var end = await repository.GetLatestAsync(shopId, to, cancellationToken);

            response.Listings = end
                .Select(e =>
                {
                    before.TryGetValue(e.ListingId, out var b);
                    return new EtsyListingPeriodViewsDto
                    {
                        ListingId = e.ListingId,
                        Views = Math.Max(0, e.Views - (b?.Views ?? 0)),
                        Favorites = Math.Max(0, e.Favorites - (b?.Favorites ?? 0)),
                    };
                })
                .OrderByDescending(x => x.Views)
                .ThenByDescending(x => x.Favorites)
                .ToList();
            response.Views = response.Listings.Sum(x => x.Views);
            response.Favorites = response.Listings.Sum(x => x.Favorites);
            return response;
        }

        /// <summary>Ngày dạng yyyy-MM-dd.</summary>
        private static string Iso(DateOnly date) => date.ToString(FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
    }
}
