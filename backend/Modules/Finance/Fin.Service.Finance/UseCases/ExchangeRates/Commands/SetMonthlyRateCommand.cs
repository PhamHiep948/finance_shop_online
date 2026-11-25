// Yêu cầu lưu tỷ giá tự nhập của một tháng (yyyy-MM): 1 EUR = EurToUsd USD.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Commands
{
    /// <summary>Yêu cầu lưu tỷ giá tự nhập của một tháng (yyyy-MM): 1 EUR = EurToUsd USD.</summary>
    public sealed class SetMonthlyRateCommand : IRequest<Response<FxMonthlyResponse>>
    {
        public string Month { get; set; } = string.Empty;
        public decimal EurToUsd { get; set; }
    }
}
