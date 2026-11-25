// Yêu cầu lấy sản phẩm đang bán và hết hàng kèm lượt xem / yêu thích tích lũy (theo khoảng ngày: GetEtsyListingViewsQuery).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>
    /// Yêu cầu lấy sản phẩm đang bán và hết hàng kèm lượt xem / yêu thích tích lũy (theo khoảng ngày: GetEtsyListingViewsQuery).
    /// </summary>
    public sealed class GetEtsyListingsQuery : IRequest<Response<List<EtsyListingDto>>>
    {
    }
}
