// Yêu cầu lấy doanh số Etsy; From / To là ngày (yyyy-MM-dd), tính cả hai đầu.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>Yêu cầu lấy doanh số Etsy; From / To là ngày (yyyy-MM-dd), tính cả hai đầu.</summary>
    public sealed class GetEtsySalesQuery : IRequest<Response<EtsySalesResponse>>
    {
        public string? From { get; set; }
        public string? To { get; set; }
    }
}
