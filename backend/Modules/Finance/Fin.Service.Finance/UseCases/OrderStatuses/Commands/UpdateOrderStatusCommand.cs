// Yêu cầu sửa trạng thái đơn; trường để trống thì giữ nguyên.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Commands
{
    /// <summary>Yêu cầu sửa tên / màu / đặt làm mặc định của trạng thái đơn; trường để trống (null) thì giữ nguyên.</summary>
    public sealed class UpdateOrderStatusCommand : IRequest<Response<OrderStatusResponse>>
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public string? Color { get; set; }
        public bool? IsDefault { get; set; }
    }
}
