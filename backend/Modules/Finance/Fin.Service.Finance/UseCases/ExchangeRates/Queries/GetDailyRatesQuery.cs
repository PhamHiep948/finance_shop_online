// Yêu cầu lấy mọi tỷ giá tự nhập theo ngày (frontend dùng để quy đổi số tiền).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries
{
    /// <summary>Yêu cầu lấy mọi tỷ giá tự nhập theo ngày (frontend dùng để quy đổi số tiền).</summary>
    public sealed class GetDailyRatesQuery : IRequest<Response<List<FxDailyResponse>>>
    {
    }
}
