// Yêu cầu lấy danh sách shop.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Queries
{
    /// <summary>Yêu cầu lấy mọi shop kèm số khoản đang dùng và tình trạng key / kết nối Etsy.</summary>
    public sealed class GetShopsQuery : IRequest<Response<List<ShopResponse>>>
    {
    }
}
