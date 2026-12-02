// Yêu cầu thêm trạng thái đơn.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Commands
{
    /// <summary>Yêu cầu thêm trạng thái đơn: tên, màu (#RRGGBB, để trống = màu xám), có đặt làm mặc định không.</summary>
    public sealed class CreateOrderStatusCommand : IRequest<Response<OrderStatusResponse>>
    {
        public string? Name { get; set; }
        public string? Color { get; set; }
        public bool IsDefault { get; set; }
    }
}
