// Yêu cầu lấy đơn Etsy đã thanh toán trong khoảng ngày (yyyy-MM-dd).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>Yêu cầu lấy đơn Etsy đã thanh toán trong khoảng ngày (yyyy-MM-dd).</summary>
    public sealed class GetEtsyOrdersQuery : IRequest<Response<List<EtsyOrderDto>>>
    {
        /// <summary>Shop cần lấy đơn.</summary>
        public long ShopId { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
    }
}
