// Yêu cầu xóa tỷ giá tự nhập của một tháng (yyyy-MM).
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Commands
{
    /// <summary>Yêu cầu xóa tỷ giá tự nhập của một tháng (yyyy-MM).</summary>
    public sealed class DeleteMonthlyRateCommand : IRequest<Response<bool>>
    {
        public string Month { get; set; } = string.Empty;
    }
}
