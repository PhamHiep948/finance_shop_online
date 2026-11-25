// Yêu cầu xóa tỷ giá tự nhập của một ngày (Date dạng yyyy-MM-dd).
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Commands
{
    /// <summary>Yêu cầu xóa tỷ giá tự nhập của một ngày (Date dạng yyyy-MM-dd).</summary>
    public sealed class DeleteDailyRateCommand : IRequest<Response<bool>>
    {
        public string Date { get; set; } = string.Empty;
    }
}
