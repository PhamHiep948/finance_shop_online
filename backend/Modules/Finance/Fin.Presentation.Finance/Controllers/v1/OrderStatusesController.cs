// API /api/v1/order-statuses: quản lý trạng thái đơn (tên, màu, trạng thái mặc định cho đơn mới).
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.OrderStatuses.Commands;
using Fin.Service.Finance.UseCases.OrderStatuses.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Quản lý trạng thái đơn.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/order-statuses")]
    public sealed class OrderStatusesController : BaseApiController
    {
        /// <summary>GET: mọi trạng thái đơn kèm số đơn đang dùng.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAsync() => Ok(await Mediator.Send(new GetOrderStatusesQuery()));

        /// <summary>POST: thêm trạng thái đơn.</summary>
        [HttpPost]
        public async Task<IActionResult> CreateAsync(OrderStatusRequest request) =>
            Ok(await Mediator.Send(new CreateOrderStatusCommand { Name = request.Name, Color = request.Color, IsDefault = request.IsDefault == true }));

        /// <summary>PUT /{id}: sửa tên / màu / đặt làm mặc định.</summary>
        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateAsync(long id, OrderStatusRequest request) =>
            Ok(await Mediator.Send(new UpdateOrderStatusCommand { Id = id, Name = request.Name, Color = request.Color, IsDefault = request.IsDefault }));

        /// <summary>DELETE /{id}: xóa trạng thái (các đơn đang dùng chuyển sang trạng thái mặc định).</summary>
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteAsync(long id) => Ok(await Mediator.Send(new DeleteOrderStatusCommand { Id = id }));
    }
}
