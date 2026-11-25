// Handler xử lý: lượt xem / yêu thích của sản phẩm trong khoảng ngày. Ghi số của hôm nay trước, để khoảng kết thúc hôm nay luôn mới.
using System.Globalization;
using Fin.Infrastructure.Finance.Interfaces;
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
        private readonly IEtsyClient _etsyClient;
        private readonly EtsyListingStats _stats;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyListingViewsHandler(IEtsyClient etsyClient, EtsyListingStats stats)
        {
            _etsyClient = etsyClient;
            _stats = stats;
        }

        /// <summary>
        /// Lượt xem / yêu thích của sản phẩm trong khoảng ngày. Ghi số của hôm nay trước, để khoảng kết thúc hôm nay luôn mới.
        /// </summary>
        public async Task<Response<EtsyListingViewsResponse>> Handle(GetEtsyListingViewsQuery request, CancellationToken cancellationToken)
        {
            var from = DateOnly.ParseExact(request.From!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            var to = DateOnly.ParseExact(request.To!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            if (to < from)
            {
                (from, to) = (to, from);
            }

            await _stats.RecordAsync(await _etsyClient.GetListingsAsync(cancellationToken), cancellationToken);
            return Response<EtsyListingViewsResponse>.Ok(await _stats.GetPeriodAsync(from, to, cancellationToken));
        }
    }
}
