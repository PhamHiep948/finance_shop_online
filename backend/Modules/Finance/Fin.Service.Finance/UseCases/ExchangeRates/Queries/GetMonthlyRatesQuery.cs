// Yêu cầu lấy mọi tỷ giá tự nhập theo tháng.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries
{
    /// <summary>Yêu cầu lấy mọi tỷ giá tự nhập theo tháng.</summary>
    public sealed class GetMonthlyRatesQuery : IRequest<Response<List<FxMonthlyResponse>>>
    {
    }
}
