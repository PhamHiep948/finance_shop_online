// Handler xử lý: lượt xem / yêu thích của sản phẩm trong khoảng ngày. Ghi số của hôm nay trước, để khoảng kết thúc hôm nay luôn mới.
using System.Globalization;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: lượt xem / yêu thích của sản phẩm trong khoảng ngày. Ghi số của hôm nay trước, để khoảng kết thúc hôm nay luôn mới.
    /// </summary>
    public sealed class GetEtsyListingViewsHandler : IRequestHandler<GetEtsyListingViewsQuery, Response<EtsyListingViewsResponse>>
    {
        private readonly EtsyShopAccess _shops;
        private readonly EtsyListingStats _stats;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyListingViewsHandler(EtsyShopAccess shops, EtsyListingStats stats)
        {
            _shops = shops;
            _stats = stats;
        }

        /// <summary>
        /// Lượt xem / yêu thích của sản phẩm thuộc shop trong khoảng ngày. Ghi số của hôm nay trước, để khoảng kết thúc hôm nay luôn mới.
        /// </summary>
        public async Task<Response<EtsyListingViewsResponse>> Handle(GetEtsyListingViewsQuery request, CancellationToken cancellationToken)
        {
            var from = DateOnly.ParseExact(request.From!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            var to = DateOnly.ParseExact(request.To!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            if (to < from)
            {
                (from, to) = (to, from);
            }

            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<EtsyListingViewsResponse>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            await _stats.RecordAsync(request.ShopId, await client.GetListingsAsync(cancellationToken), cancellationToken);
            return Response<EtsyListingViewsResponse>.Ok(await _stats.GetPeriodAsync(request.ShopId, from, to, cancellationToken));
        }
    }
}
