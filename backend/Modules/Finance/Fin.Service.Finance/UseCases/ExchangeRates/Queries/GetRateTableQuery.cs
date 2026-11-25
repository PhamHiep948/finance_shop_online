// Yêu cầu lấy bảng tỷ giá theo tháng từ From đến To (yyyy-MM).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries
{
    /// <summary>Yêu cầu lấy bảng tỷ giá theo tháng từ From đến To (yyyy-MM).</summary>
    public sealed class GetRateTableQuery : IRequest<Response<List<FxMonthRowResponse>>>
    {
        public string? From { get; set; }
        public string? To { get; set; }
    }
}
