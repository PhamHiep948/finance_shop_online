// Handler xử lý: lấy đơn Etsy để xem trước khi nhập: tối đa 1 năm mỗi lần → đổi thành dữ liệu khoản thu (giữ đúng loại tiền) →
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Exceptions;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: lấy đơn Etsy để xem trước khi nhập: tối đa 1 năm mỗi lần → đổi thành dữ liệu khoản thu (giữ đúng loại tiền) →
    /// </summary>
    public sealed class GetEtsyOrdersHandler : IRequestHandler<GetEtsyOrdersQuery, Response<List<EtsyOrderDto>>>
    {
        private const int MaxDays = 366;

        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly EtsyShopAccess _shops;
        private readonly IOptionsMonitor<EtsyOptions> _options;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyOrdersHandler(IFinanceUnitOfWork unitOfWork, EtsyShopAccess shops, IOptionsMonitor<EtsyOptions> options)
        {
            _unitOfWork = unitOfWork;
            _shops = shops;
            _options = options;
        }

        /// <summary>
        /// Lấy đơn Etsy của shop để xem trước khi nhập: tối đa 1 năm mỗi lần → đổi thành dữ liệu khoản thu (giữ đúng loại tiền) →
        /// đánh dấu đơn đã nhập → sắp mới nhất trước.
        /// </summary>
        public async Task<Response<List<EtsyOrderDto>>> Handle(GetEtsyOrdersQuery request, CancellationToken cancellationToken)
        {
            var from = DateOnly.ParseExact(request.From!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            var to = DateOnly.ParseExact(request.To!, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            if (to < from)
            {
                (from, to) = (to, from);
            }
            if (to.DayNumber - from.DayNumber > MaxDays)
            {
                throw new ApiException("Mỗi lần chỉ lấy tối đa 1 năm đơn hàng.");
            }

            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<List<EtsyOrderDto>>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            var receipts = await client.GetPaidReceiptsAsync(from, to, cancellationToken);
            var orders = receipts.Select(r => EtsyOrderMapper.Map(r, _options.CurrentValue.EuVatPercent)).ToList();
            var existing = await _unitOfWork.LedgerEntryRepository.GetExistingOrderCodesAsync(
                SalesValues.ChannelEtsy, orders.Select(o => o.ReceiptId).ToList(), cancellationToken);
            orders.ForEach(o => o.Imported = existing.Contains(o.ReceiptId));

            return Response<List<EtsyOrderDto>>.Ok(orders.OrderByDescending(o => o.Date, StringComparer.Ordinal).ToList());
        }
    }
}
