// Yêu cầu lưu tỷ giá tự nhập của một ngày (Date dạng yyyy-MM-dd): 1 EUR = EurToUsd USD.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Commands
{
    /// <summary>Yêu cầu lưu tỷ giá tự nhập của một ngày (Date dạng yyyy-MM-dd): 1 EUR = EurToUsd USD.</summary>
    public sealed class SetDailyRateCommand : IRequest<Response<FxDailyResponse>>
    {
        public string Date { get; set; } = string.Empty;
        public decimal EurToUsd { get; set; }
    }
}
