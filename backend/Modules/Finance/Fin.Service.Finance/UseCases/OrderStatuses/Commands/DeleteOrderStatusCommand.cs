// Yêu cầu xóa trạng thái đơn theo id.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Commands
{
    /// <summary>Yêu cầu xóa trạng thái đơn theo id.</summary>
    public sealed class DeleteOrderStatusCommand : IRequest<Response<bool>>
    {
        public long Id { get; set; }
    }
}
