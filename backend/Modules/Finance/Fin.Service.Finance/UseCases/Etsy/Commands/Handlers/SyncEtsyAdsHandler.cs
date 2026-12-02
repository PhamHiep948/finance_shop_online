// Handler xử lý: cập nhật khoản chi quảng cáo theo Etsy cho mọi tháng mà khoảng ngày chạm tới (khoảng ngược thì tự đảo).
using System.Globalization;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>
    /// Handler MediatR: cập nhật khoản chi quảng cáo theo Etsy cho mọi tháng mà khoảng ngày chạm tới (khoảng ngược thì tự đảo).
    /// </summary>
    public sealed class SyncEtsyAdsHandler : IRequestHandler<SyncEtsyAdsCommand, Response<EtsyAdsSyncResponse>>
    {
        private readonly EtsyAdsImporter _importer;
        private readonly EtsyShopAccess _shops;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public SyncEtsyAdsHandler(EtsyAdsImporter importer, EtsyShopAccess shops)
        {
            _importer = importer;
            _shops = shops;
        }

        /// <summary>
        /// Cập nhật khoản chi quảng cáo của shop theo Etsy cho mọi tháng mà khoảng ngày chạm tới (khoảng ngược thì tự đảo).
        /// </summary>
        public async Task<Response<EtsyAdsSyncResponse>> Handle(SyncEtsyAdsCommand request, CancellationToken cancellationToken)
        {
            var from = DateOnly.ParseExact(request.From!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            var to = DateOnly.ParseExact(request.To!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            if (to < from)
            {
                (from, to) = (to, from);
            }
            if (!await _shops.ExistsAsync(request.ShopId, cancellationToken))
            {
                return Response<EtsyAdsSyncResponse>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            var result = await _importer.SyncAsync(request.ShopId, new DateOnly(from.Year, from.Month, 1), new DateOnly(to.Year, to.Month, 1),
                "Cập nhật phí quảng cáo từ Etsy", cancellationToken);
            return Response<EtsyAdsSyncResponse>.Ok(result);
        }
    }
}
