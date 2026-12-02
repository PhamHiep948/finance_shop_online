// Yêu cầu lấy phí quảng cáo Etsy; From / To là ngày (yyyy-MM-dd), tính cả hai đầu.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>Yêu cầu lấy phí quảng cáo Etsy; From / To là ngày (yyyy-MM-dd), tính cả hai đầu.</summary>
    public sealed class GetEtsyFeesQuery : IRequest<Response<EtsyFeesResponse>>
    {
        /// <summary>Shop cần xem.</summary>
        public long ShopId { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
    }
}
