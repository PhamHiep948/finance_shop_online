// Yêu cầu lấy tỷ giá đang dùng hôm nay.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries
{
    /// <summary>Yêu cầu lấy tỷ giá đang dùng hôm nay.</summary>
    public sealed class GetCurrentRateQuery : IRequest<Response<FxCurrentResponse>>
    {
    }
}
