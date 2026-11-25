// Yêu cầu lấy từng ngày của một tháng (yyyy-MM) cho lịch tỷ giá.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries
{
    /// <summary>Yêu cầu lấy từng ngày của một tháng (yyyy-MM) cho lịch tỷ giá.</summary>
    public sealed class GetDayTableQuery : IRequest<Response<List<FxDayRowResponse>>>
    {
        public string? Month { get; set; }
    }
}
