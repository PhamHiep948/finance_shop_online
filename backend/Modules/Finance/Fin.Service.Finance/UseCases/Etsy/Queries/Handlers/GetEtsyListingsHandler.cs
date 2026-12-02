// Handler xử lý: lấy sản phẩm Etsy: ghi số lượt xem / yêu thích làm số của hôm nay (để sau tính được theo khoảng ngày), rồi trả danh
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: lấy sản phẩm Etsy: ghi số lượt xem / yêu thích làm số của hôm nay (để sau tính được theo khoảng ngày), rồi trả danh
    /// </summary>
    public sealed class GetEtsyListingsHandler : IRequestHandler<GetEtsyListingsQuery, Response<List<EtsyListingDto>>>
    {
        private readonly EtsyShopAccess _shops;
        private readonly EtsyListingStats _stats;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyListingsHandler(EtsyShopAccess shops, EtsyListingStats stats)
        {
            _shops = shops;
            _stats = stats;
        }

        /// <summary>
        /// Lấy sản phẩm Etsy của shop: ghi số lượt xem / yêu thích làm số của hôm nay (để sau tính được theo khoảng ngày), rồi trả danh
        /// sách không trùng, nhiều lượt xem trước.
        /// </summary>
        public async Task<Response<List<EtsyListingDto>>> Handle(GetEtsyListingsQuery request, CancellationToken cancellationToken)
        {
            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<List<EtsyListingDto>>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            var listings = await client.GetListingsAsync(cancellationToken);
            await _stats.RecordAsync(request.ShopId, listings, cancellationToken);
            var result = listings
                .DistinctBy(l => l.ListingId)
                .Select(l => new EtsyListingDto
                {
                    ListingId = l.ListingId,
                    Title = l.Title,
                    State = l.State,
                    Url = l.Url,
                    ImageUrl = l.ImageUrl,
                    Views = l.Views,
                    Favorites = l.Favorites,
                    Stock = l.Quantity,
                    Price = l.Price,
                    Currency = l.Currency,
                })
                .OrderByDescending(l => l.Views)
                .ThenByDescending(l => l.Favorites)
                .ToList();
            return Response<List<EtsyListingDto>>.Ok(result);
        }
    }
}
