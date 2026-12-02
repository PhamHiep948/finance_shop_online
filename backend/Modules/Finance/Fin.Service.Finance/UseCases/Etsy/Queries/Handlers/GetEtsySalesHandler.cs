// Handler xử lý: thống kê doanh số Etsy trong khoảng ngày: số đơn, số sản phẩm bán, doanh thu (trước thuế, cùng cách tính với Khoản
using System.Globalization;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: thống kê doanh số Etsy trong khoảng ngày: số đơn, số sản phẩm bán, doanh thu (trước thuế, cùng cách tính với Khoản
    /// </summary>
    public sealed class GetEtsySalesHandler : IRequestHandler<GetEtsySalesQuery, Response<EtsySalesResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly EtsyShopAccess _shops;
        private readonly IOptionsMonitor<EtsyOptions> _options;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsySalesHandler(IFinanceUnitOfWork unitOfWork, EtsyShopAccess shops, IOptionsMonitor<EtsyOptions> options)
        {
            _unitOfWork = unitOfWork;
            _shops = shops;
            _options = options;
        }

        /// <summary>
        /// Thống kê doanh số Etsy của shop trong khoảng ngày: số đơn, số sản phẩm bán, doanh thu (trước thuế, cùng cách tính với Khoản
        /// thu), và doanh số từng sản phẩm. Tiền quy sang USD theo tỷ giá ngày của từng đơn.
        /// </summary>
        public async Task<Response<EtsySalesResponse>> Handle(GetEtsySalesQuery request, CancellationToken cancellationToken)
        {
            var from = DateOnly.ParseExact(request.From!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            var to = DateOnly.ParseExact(request.To!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            if (to < from)
            {
                (from, to) = (to, from);
            }

            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<EtsySalesResponse>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            var receipts = await client.GetPaidReceiptsAsync(from, to, cancellationToken);
            var rates = await FxRateBook.LoadAsync(_unitOfWork, cancellationToken);
            var vat = _options.CurrentValue.EuVatPercent;
            var lines = receipts
                .SelectMany(r => r.Items.Where(i => i.ListingId != 0).Select(i => (Receipt: r, Item: i)))
                .ToList();

            return Response<EtsySalesResponse>.Ok(new EtsySalesResponse
            {
                From = from.ToString(FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture),
                To = to.ToString(FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture),
                Orders = receipts.Count,
                Items = receipts.Sum(r => r.Items.Sum(i => i.Quantity)),
                Revenue = receipts.Sum(r => decimal.Round(
                    EtsyOrderMapper.Map(r, vat).Amount * rates.ToUsdRate(r.Currency, r.Created), 2, MidpointRounding.AwayFromZero)),
                Listings = lines
                    .GroupBy(x => x.Item.ListingId)
                    .Select(g => new EtsyListingSalesDto
                    {
                        ListingId = g.Key,
                        Sold = g.Sum(x => x.Item.Quantity),
                        Orders = g.Select(x => x.Receipt.ReceiptId).Distinct().Count(),
                        Revenue = decimal.Round(
                            g.Sum(x => x.Item.Price * x.Item.Quantity * rates.ToUsdRate(x.Receipt.Currency, x.Receipt.Created)),
                            2, MidpointRounding.AwayFromZero),
                    })
                    .ToList(),
            });
        }
    }
}
