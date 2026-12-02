// Yêu cầu lấy mọi trạng thái đơn.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Queries
{
    /// <summary>Yêu cầu lấy mọi trạng thái đơn kèm số đơn đang dùng.</summary>
    public sealed class GetOrderStatusesQuery : IRequest<Response<List<OrderStatusResponse>>>
    {
    }
}
