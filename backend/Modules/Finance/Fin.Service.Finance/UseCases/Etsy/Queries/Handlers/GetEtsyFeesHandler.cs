// Handler xử lý: lấy phí quảng cáo Etsy theo tháng và theo khoảng ngày (khoảng ngược thì tự đảo).
using System.Globalization;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy phí quảng cáo Etsy theo tháng và theo khoảng ngày (khoảng ngược thì tự đảo).</summary>
    public sealed class GetEtsyFeesHandler : IRequestHandler<GetEtsyFeesQuery, Response<EtsyFeesResponse>>
    {
        private readonly EtsyAdsImporter _importer;
        private readonly EtsyShopAccess _shops;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyFeesHandler(EtsyAdsImporter importer, EtsyShopAccess shops)
        {
            _importer = importer;
            _shops = shops;
        }

        /// <summary>Lấy phí quảng cáo Etsy của shop theo tháng và theo khoảng ngày (khoảng ngược thì tự đảo).</summary>
        public async Task<Response<EtsyFeesResponse>> Handle(GetEtsyFeesQuery request, CancellationToken cancellationToken)
        {
            var from = DateOnly.ParseExact(request.From!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            var to = DateOnly.ParseExact(request.To!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            if (to < from)
            {
                (from, to) = (to, from);
            }
            if (!await _shops.ExistsAsync(request.ShopId, cancellationToken))
            {
                return Response<EtsyFeesResponse>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            return Response<EtsyFeesResponse>.Ok(await _importer.GetAsync(request.ShopId, from, to, cancellationToken));
        }
    }
}
