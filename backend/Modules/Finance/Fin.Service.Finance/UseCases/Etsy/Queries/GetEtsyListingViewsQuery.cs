// Yêu cầu lấy lượt xem / yêu thích của sản phẩm trong khoảng ngày; From / To là ngày (yyyy-MM-dd), tính cả hai đầu.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>
    /// Yêu cầu lấy lượt xem / yêu thích của sản phẩm trong khoảng ngày; From / To là ngày (yyyy-MM-dd), tính cả hai đầu.
    /// </summary>
    public sealed class GetEtsyListingViewsQuery : IRequest<Response<EtsyListingViewsResponse>>
    {
        /// <summary>Shop cần xem.</summary>
        public long ShopId { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
    }
}
