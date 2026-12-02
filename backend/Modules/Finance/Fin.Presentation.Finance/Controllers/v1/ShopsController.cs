// API /api/v1/shops: quản lý shop (tên, màu, key Etsy của từng shop).
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Shops.Commands;
using Fin.Service.Finance.UseCases.Shops.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Quản lý shop.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/shops")]
    public sealed class ShopsController : BaseApiController
    {
        /// <summary>GET: mọi shop kèm số khoản đang dùng, tình trạng key và kết nối Etsy.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAsync() => Ok(await Mediator.Send(new GetShopsQuery()));

        /// <summary>POST: thêm shop.</summary>
        [HttpPost]
        public async Task<IActionResult> CreateAsync(ShopRequest request) =>
            Ok(await Mediator.Send(new CreateShopCommand
            {
                Name = request.Name, Color = request.Color, ApiKey = request.ApiKey, SharedSecret = request.SharedSecret, EtsyShopId = request.EtsyShopId,
            }));

        /// <summary>PUT /{id}: sửa tên / màu / key Etsy.</summary>
        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateAsync(long id, ShopRequest request) =>
            Ok(await Mediator.Send(new UpdateShopCommand
            {
                Id = id, Name = request.Name, Color = request.Color, ApiKey = request.ApiKey, SharedSecret = request.SharedSecret, EtsyShopId = request.EtsyShopId,
            }));

        /// <summary>DELETE /{id}: xóa shop không còn khoản nào.</summary>
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteAsync(long id) => Ok(await Mediator.Send(new DeleteShopCommand { Id = id }));
    }
}
