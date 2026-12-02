// Yêu cầu lấy trạng thái key và kết nối Etsy.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>Yêu cầu lấy trạng thái key và kết nối Etsy.</summary>
    public sealed class GetEtsyStatusQuery : IRequest<Response<EtsyStatusResponse>>
    {
        /// <summary>Shop cần xem.</summary>
        public long ShopId { get; set; }
    }
}
